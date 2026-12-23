import { Routes } from '@angular/router';
import { ApplicationListComponent } from './pages/application-list.component';
import { ApplicationFormComponent } from './pages/application-form.component';
import { ApplicationDetailComponent } from './pages/application-detail.component';

export const routes: Routes = [
  { path: '', component: ApplicationListComponent },
  { path: 'new', component: ApplicationFormComponent },
  { path: 'applications/:id/edit', component: ApplicationFormComponent },
  { path: 'applications/:id', component: ApplicationDetailComponent },
  { path: '**', redirectTo: '' },
];
