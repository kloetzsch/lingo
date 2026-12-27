import { Routes } from '@angular/router';
import { AdminPage } from './admin-page';
import { StartPage } from './start-page';

export const routes: Routes = [
  { path: '', component: StartPage },
  { path: 'verwaltung', component: AdminPage },
];
