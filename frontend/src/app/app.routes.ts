import { Routes } from '@angular/router';
import { AdminPage } from './admin-page';
import { PracticePage } from './practice-page';
import { StartPage } from './start-page';

export const routes: Routes = [
  { path: '', component: StartPage },
  { path: 'ueben', component: PracticePage },
  { path: 'ueben/:lessonId', component: PracticePage },
  { path: 'verwaltung', component: AdminPage },
];
