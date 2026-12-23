import { Routes } from '@angular/router';
import { ApplicationListComponent } from './pages/application-list.component';
import { ApplicationFormComponent } from './pages/application-form.component';
import { ApplicationDetailComponent } from './pages/application-detail.component';
import { LoginComponent } from './auth/login.component';
import { RegisterComponent } from './auth/register.component';
import { authGuard } from './auth/auth.guard';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: '', component: ApplicationListComponent, canActivate: [authGuard] },
  { path: 'new', component: ApplicationFormComponent, canActivate: [authGuard] },
  { path: 'applications/:id/edit', component: ApplicationFormComponent, canActivate: [authGuard] },
  { path: 'applications/:id', component: ApplicationDetailComponent, canActivate: [authGuard] },
  { path: '**', redirectTo: '' },
];
