import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  template: `
    <header class="topbar">
      <strong>Job Tracker</strong>
      <nav>
        <a routerLink="/">Applications</a>
        <a routerLink="/new" class="btn">+ New application</a>
      </nav>
    </header>
    <main><router-outlet /></main>
  `,
})
export class App {}
