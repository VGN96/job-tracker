import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './auth/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  template: `
    <header class="topbar">
      <strong>Job Tracker</strong>
      <nav>
        @if (auth.isLoggedIn()) {
          <a routerLink="/">Applications</a>
          <a routerLink="/new" class="btn">+ New application</a>
          <span class="who">{{ auth.email() }}</span>
          <button class="link" (click)="signOut()">Sign out</button>
        } @else {
          <a routerLink="/login">Sign in</a>
          <a routerLink="/register" class="btn">Create account</a>
        }
      </nav>
    </header>
    <main><router-outlet /></main>
  `,
})
export class App {
  readonly auth = inject(AuthService);
  private router = inject(Router);

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
