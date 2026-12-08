import { afterRenderEffect, ChangeDetectionStrategy, Component, computed, effect, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { Button } from 'primeng/button';
import { Loader } from '@/app/shared/components/loader/loader';
import { FloorPlanService } from './floor-plan.service';
import { capacityLabel, describeResource, elementKey, MapResource, resourceCode, resourceName } from './map-resource';

type PlanStatus = 'idle' | 'loading' | 'ready' | 'error';

interface TooltipState {
    resourceId: string;
    x: number;
    y: number;
    below: boolean;
}

/** Zoom e deslocamento da planta: translate(x, y) scale(scale), a partir do canto superior esquerdo. */
interface ViewState {
    scale: number;
    x: number;
    y: number;
}

interface DragState {
    pointerId: number;
    startX: number;
    startY: number;
    origin: ViewState;
    moved: boolean;
}

interface PinchState {
    distance: number;
    center: { x: number; y: number };
    origin: ViewState;
}

const RESOURCE_SELECTOR = '[data-component="ROOM"], [data-component="DESK"]';
const STATE_CLASSES = ['map-resource--available', 'map-resource--unavailable', 'map-resource--selected'];
/** Altura aproximada da dica mais a margem. */
const TOOLTIP_CLEARANCE = 80;
const DEFAULT_VIEW: ViewState = { scale: 1, x: 0, y: 0 };
const MIN_SCALE = 1;
const MAX_SCALE = 8;
const ZOOM_STEP = 1.5;
/** Fração da área visível percorrida a cada seta. */
const PAN_STEP = 0.1;
const DRAG_THRESHOLD = 4;
/**
 * Hachura das indisponíveis, para que o estado não dependa só da cor. Fica nas
 * unidades da planta (cerca de 15 cm por unidade) e é colorida pelo SCSS.
 */
const HATCH_DEFS =
    '<defs><pattern id="saea-map-hatch" patternUnits="userSpaceOnUse" width="1.6" height="1.6" patternTransform="rotate(45)">' +
    '<rect class="map-hatch__background" width="1.6" height="1.6"/><rect class="map-hatch__stripe" width="0.6" height="1.6"/></pattern></defs>';

let nextId = 0;

/**
 * Elementos sem recurso correspondente ficam com o desenho neutro. Numa mesa sem recurso próprio, a
 * seleção sobe para a sala que a contém (ex.: mesas de uma cabine).
 */
@Component({
    selector: 'app-floor-map',
    imports: [Button, Loader],
    templateUrl: './floor-map.html',
    styleUrl: './floor-map.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class FloorMap {
    private readonly plans = inject(FloorPlanService);
    private readonly sanitizer = inject(DomSanitizer);

    readonly svgKey = input<string | null>(null);
    /** Alternativa a svgKey, usada nos testes. */
    readonly svgMarkup = input<string | null>(null);
    readonly ariaLabel = input('Planta do pavimento');
    readonly resources = input<readonly MapResource[]>([]);
    readonly selectedId = input<string | null>(null);

    readonly resourceSelected = output<MapResource>();
    readonly unavailableSelected = output<MapResource>();

    protected readonly hintId = `floor-map-hint-${nextId++}`;
    protected readonly svgHtml = signal<SafeHtml | null>(null);
    protected readonly status = signal<PlanStatus>('idle');
    protected readonly view = signal<ViewState>(DEFAULT_VIEW);
    protected readonly dragging = signal(false);
    protected readonly transform = computed(() => `translate(${this.view().x}px, ${this.view().y}px) scale(${this.view().scale})`);
    protected readonly canZoomIn = computed(() => this.view().scale < MAX_SCALE);
    protected readonly zoomed = computed(() => this.view().scale > MIN_SCALE);

    private readonly tooltipState = signal<TooltipState | null>(null);
    private readonly resourcesByKey = computed(() => new Map(this.resources().map((resource) => [resource.externalId.toUpperCase(), resource])));
    private readonly container = viewChild.required<ElementRef<HTMLElement>>('container');
    private readonly stage = viewChild.required<ElementRef<HTMLElement>>('stage');
    private drag: DragState | null = null;
    private readonly touches = new Map<number, { x: number; y: number }>();
    private pinch: PinchState | null = null;
    private suppressClick = false;

    protected readonly tooltip = computed(() => {
        const state = this.tooltipState();
        const resource = state && this.resources().find((item) => item.id === state.resourceId);
        if (!state || !resource) return null;

        const name = resourceName(resource);
        const code = resourceCode(resource);
        return { ...state, name, code: name.endsWith(code) ? null : code, capacity: capacityLabel(resource), available: resource.available };
    });

    constructor() {
        effect((onCleanup) => {
            const markup = this.svgMarkup();
            const key = this.svgKey();

            if (markup) {
                this.render(markup);
                return;
            }
            if (!key) {
                this.svgHtml.set(null);
                this.status.set('idle');
                return;
            }

            this.status.set('loading');
            const subscription = this.plans.load(key).subscribe({
                next: (svg) => this.render(svg),
                error: () => {
                    this.svgHtml.set(null);
                    this.status.set('error');
                }
            });
            onCleanup(() => subscription.unsubscribe());
        });

        afterRenderEffect(() => {
            this.svgHtml();
            this.applyStates(this.resourcesByKey(), this.selectedId());
        });

        // A dica fecha com Esc sem que a pessoa precise mover o ponteiro ou o foco (WCAG 1.4.13).
        effect((onCleanup) => {
            if (!this.tooltipState()) return;
            const escape = (event: KeyboardEvent) => {
                if (event.key === 'Escape') this.hideTooltip();
            };
            document.addEventListener('keydown', escape);
            onCleanup(() => document.removeEventListener('keydown', escape));
        });
    }

    protected onClick(event: MouseEvent): void {
        if (this.suppressClick) {
            this.suppressClick = false;
            return;
        }
        this.select(event.target);
    }

    protected onKeyDown(event: KeyboardEvent): void {
        if (event.altKey || event.ctrlKey || event.metaKey) return;
        if (this.handleKey(event.key, event.target)) event.preventDefault();
    }

    protected onWheel(event: WheelEvent): void {
        const delta = event.deltaMode === WheelEvent.DOM_DELTA_LINE ? event.deltaY * 16 : event.deltaY;
        if (this.zoomBy(Math.exp(-delta * 0.002), this.pointerPosition(event))) event.preventDefault();
    }

    protected onPointerDown(event: PointerEvent): void {
        if (event.pointerType === 'touch') {
            this.touches.set(event.pointerId, this.pointerPosition(event));
            if (this.touches.size === 2) {
                this.startPinch();
                return;
            }
        }
        this.suppressClick = false;
        if (event.button !== 0 || !this.zoomed()) return;
        this.drag = { pointerId: event.pointerId, startX: event.clientX, startY: event.clientY, origin: this.view(), moved: false };
    }

    protected onPointerMove(event: PointerEvent): void {
        if (this.touches.has(event.pointerId)) {
            this.touches.set(event.pointerId, this.pointerPosition(event));
            if (this.pinch) {
                this.movePinch(this.pinch);
                return;
            }
        }

        const drag = this.drag;
        if (!drag || drag.pointerId !== event.pointerId) return;

        const dx = event.clientX - drag.startX;
        const dy = event.clientY - drag.startY;
        if (!drag.moved) {
            if (Math.hypot(dx, dy) < DRAG_THRESHOLD) return;
            drag.moved = true;
            this.dragging.set(true);
            this.stage().nativeElement.setPointerCapture?.(event.pointerId);
        }
        this.setView({ scale: drag.origin.scale, x: drag.origin.x + dx, y: drag.origin.y + dy });
    }

    protected onPointerUp(event: PointerEvent): void {
        this.touches.delete(event.pointerId);
        if (this.pinch && this.touches.size < 2) this.pinch = null;

        if (!this.drag || this.drag.pointerId !== event.pointerId) return;
        this.suppressClick = this.drag.moved && event.type === 'pointerup';
        this.drag = null;
        this.dragging.set(false);
    }

    /** No toque o ponteiro "sai" logo após tocar; a dica fica até o próximo toque. */
    protected onPointerLeave(event: PointerEvent): void {
        if (event.pointerType !== 'touch') this.hideTooltip();
    }

    protected zoomIn(): void {
        this.zoomBy(ZOOM_STEP);
    }

    protected zoomOut(): void {
        this.zoomBy(1 / ZOOM_STEP);
    }

    protected resetView(): boolean {
        return this.setView(DEFAULT_VIEW);
    }

    protected showTooltip(target: EventTarget | null): void {
        const hit = this.resolve(target);
        if (!hit) {
            this.hideTooltip();
            return;
        }
        if (this.tooltipState()?.resourceId === hit.resource.id) return;

        const box = this.container().nativeElement.getBoundingClientRect();
        const rect = hit.element.getBoundingClientRect();
        const below = rect.top - box.top < TOOLTIP_CLEARANCE;
        this.tooltipState.set({
            resourceId: hit.resource.id,
            x: Math.min(Math.max(rect.left + rect.width / 2 - box.left, 0), box.width),
            y: (below ? rect.bottom : rect.top) - box.top,
            below
        });
    }

    protected hideTooltip(): void {
        this.tooltipState.set(null);
    }

    private handleKey(key: string, target: EventTarget | null): boolean {
        switch (key) {
            case 'Enter':
            case ' ':
                return this.select(target);
            case '+':
            case '=':
                return this.zoomBy(ZOOM_STEP);
            case '-':
                return this.zoomBy(1 / ZOOM_STEP);
            case '0':
                return this.resetView();
            case 'ArrowLeft':
                return this.panBy(1, 0);
            case 'ArrowRight':
                return this.panBy(-1, 0);
            case 'ArrowUp':
                return this.panBy(0, 1);
            case 'ArrowDown':
                return this.panBy(0, -1);
            default:
                return false;
        }
    }

    /** Amplia ou reduz mantendo parado o ponto informado (por padrão, o centro da área). */
    private zoomBy(factor: number, point?: { x: number; y: number }): boolean {
        const { width, height } = this.container().nativeElement.getBoundingClientRect();
        const { x: px, y: py } = point ?? { x: width / 2, y: height / 2 };
        const current = this.view();
        const scale = Math.min(Math.max(current.scale * factor, MIN_SCALE), MAX_SCALE);
        const ratio = scale / current.scale;
        return this.setView({ scale, x: px - (px - current.x) * ratio, y: py - (py - current.y) * ratio });
    }

    private startPinch(): void {
        const [a, b] = [...this.touches.values()];
        this.drag = null;
        this.dragging.set(false);
        this.suppressClick = true;
        this.pinch = { distance: Math.max(Math.hypot(b.x - a.x, b.y - a.y), 1), center: { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }, origin: this.view() };
    }

    /**
     * Amplia na proporção em que os dedos se afastam, mantendo sob o centro deles o ponto da planta que
     * estava lá no início do gesto (assim, mover os dois dedos juntos também desloca a planta).
     */
    private movePinch(pinch: PinchState): void {
        const [a, b] = [...this.touches.values()];
        const { origin } = pinch;
        const scale = Math.min(Math.max((origin.scale * Math.hypot(b.x - a.x, b.y - a.y)) / pinch.distance, MIN_SCALE), MAX_SCALE);
        const center = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
        const planX = (pinch.center.x - origin.x) / origin.scale;
        const planY = (pinch.center.y - origin.y) / origin.scale;
        this.setView({ scale, x: center.x - planX * scale, y: center.y - planY * scale });
    }

    /** Move a planta uma fração da área visível; a direção indica para onde o conteúdo anda. */
    private panBy(directionX: number, directionY: number): boolean {
        const { width, height } = this.container().nativeElement.getBoundingClientRect();
        const current = this.view();
        return this.setView({ ...current, x: current.x + directionX * width * PAN_STEP, y: current.y + directionY * height * PAN_STEP });
    }

    /** Aplica zoom e deslocamento sem deixar a planta menor que a área nem descobrir as bordas; retorna se algo mudou. */
    private setView(view: ViewState): boolean {
        if (this.status() !== 'ready') return false;

        const { width, height } = this.container().nativeElement.getBoundingClientRect();
        const scale = Math.min(Math.max(view.scale, MIN_SCALE), MAX_SCALE);
        const next = { scale, x: Math.min(0, Math.max(width * (1 - scale), view.x)), y: Math.min(0, Math.max(height * (1 - scale), view.y)) };
        const current = this.view();
        if (next.scale === current.scale && next.x === current.x && next.y === current.y) return false;

        this.view.set(next);
        this.hideTooltip();
        return true;
    }

    private pointerPosition(event: MouseEvent): { x: number; y: number } {
        const box = this.container().nativeElement.getBoundingClientRect();
        return { x: event.clientX - box.left, y: event.clientY - box.top };
    }

    private select(target: EventTarget | null): boolean {
        const resource = this.resolve(target)?.resource;
        if (!resource) return false;
        if (resource.available) this.resourceSelected.emit(resource);
        else this.unavailableSelected.emit(resource);
        return true;
    }

    private resolve(target: EventTarget | null): { element: Element; resource: MapResource } | undefined {
        const byKey = this.resourcesByKey();
        let element = target instanceof Element ? target.closest(RESOURCE_SELECTOR) : null;
        while (element) {
            const resource = byKey.get(elementKey(element));
            if (resource) return { element, resource };
            element = element.parentElement?.closest(RESOURCE_SELECTOR) ?? null;
        }
        return undefined;
    }

    private render(svg: string): void {
        this.svgHtml.set(this.sanitizer.bypassSecurityTrustHtml(withHatch(svg)));
        this.status.set('ready');
        this.view.set(DEFAULT_VIEW);
        this.hideTooltip();
    }

    private applyStates(byKey: ReadonlyMap<string, MapResource>, selectedId: string | null): void {
        for (const element of this.stage().nativeElement.querySelectorAll<SVGElement>(RESOURCE_SELECTOR)) {
            const resource = byKey.get(elementKey(element));
            element.classList.remove(...STATE_CLASSES);

            if (!resource) {
                for (const attribute of ['role', 'aria-label', 'tabindex', 'aria-disabled', 'aria-pressed']) element.removeAttribute(attribute);
                continue;
            }

            element.classList.add(resource.available ? 'map-resource--available' : 'map-resource--unavailable');
            element.classList.toggle('map-resource--selected', resource.id === selectedId);
            element.setAttribute('role', 'button');
            element.setAttribute('aria-label', describeResource(resource));
            element.setAttribute('aria-pressed', String(resource.id === selectedId));
            if (resource.available) {
                element.setAttribute('tabindex', '0');
                element.removeAttribute('aria-disabled');
            } else {
                element.removeAttribute('tabindex');
                element.setAttribute('aria-disabled', 'true');
            }
        }
    }
}

function withHatch(svg: string): string {
    return svg.replace(/<svg\b[^>]*>/, (tag) => tag + HATCH_DEFS);
}
