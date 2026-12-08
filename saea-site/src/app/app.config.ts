import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { ApplicationConfig, inject, LOCALE_ID, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { DialogFocusRestorer } from '@/app/core/a11y/dialog-focus-restorer';
import { VLibrasLoader } from '@/app/core/a11y/vlibras';
import { authInterceptor } from '@/app/core/auth/auth.interceptor';
import { errorInterceptor } from '@/app/core/http/error.interceptor';
import { primengPtBr } from '@/app/core/locale/primeng-pt-br';
import { SaeaPreset } from '@/app/core/theme/saea-preset';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';

import { routes } from './app.routes';

registerLocaleData(localePt, 'pt-BR');

export const appConfig: ApplicationConfig = {
    providers: [
        provideBrowserGlobalErrorListeners(),
        provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'enabled' })),
        provideHttpClient(withFetch(), withInterceptors([authInterceptor, errorInterceptor])),
        MessageService,
        provideAppInitializer(() => inject(DialogFocusRestorer).start()),
        provideAppInitializer(() => inject(VLibrasLoader).start()),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } },
        providePrimeNG({
            theme: { preset: SaeaPreset, options: { darkModeSelector: '.app-dark' } },
            translation: primengPtBr
        })
    ]
};
