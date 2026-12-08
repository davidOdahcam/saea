export type MapResourceType = 'Room' | 'Desk';

export interface MapResource {
    id: string;
    externalId: string;
    name: string;
    type: MapResourceType;
    available: boolean;
    capacity?: number | null;
}

const TYPE_LABELS: Record<MapResourceType, string> = { Room: 'Sala', Desk: 'Mesa' };

export function capacityLabel(resource: Pick<MapResource, 'capacity'>): string | null {
    const capacity = resource.capacity;
    if (!capacity || capacity <= 0) return null;
    return capacity === 1 ? 'Até 1 pessoa' : `Até ${capacity} pessoas`;
}

/** Chave do elemento SVG no formato do identificador externo: data-component + "-" + data-identification. */
export function elementKey(element: Element): string {
    return `${element.getAttribute('data-component')}-${(element.getAttribute('data-identification') ?? '').toUpperCase()}`;
}

export function resourceCode(resource: MapResource): string {
    return resource.externalId.replace(/^(ROOM|DESK)-/i, '');
}

/** As mesas da carga inicial usam o identificador como nome; nesse caso, "Mesa RDAF-00040". */
export function resourceName(resource: MapResource): string {
    return resource.name.toUpperCase() === resource.externalId.toUpperCase() ? `${TYPE_LABELS[resource.type]} ${resourceCode(resource)}` : resource.name;
}

export function describeResource(resource: MapResource): string {
    const name = resourceName(resource);
    const code = resourceCode(resource);
    const label = name.endsWith(code) ? name : `${name} (${code})`;
    const capacity = capacityLabel(resource);
    const status = resource.available ? 'disponível' : 'indisponível';
    return capacity ? `${label}, ${capacity.toLowerCase()}: ${status}` : `${label}: ${status}`;
}
