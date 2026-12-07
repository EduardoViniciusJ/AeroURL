import { Routes } from '@angular/router';

import { PublicLayoutComponent } from './layout/public-layout/public-layout.component';

// Screens live at "/" and "/app/*": every other path belongs to the API (short codes, /api, /signin-*).
export const routes: Routes = [
  {
    path: '',
    component: PublicLayoutComponent,
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./features/shorten/pages/home-page/home-page.component').then(
            (module) => module.HomePageComponent,
          ),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
