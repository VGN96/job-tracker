import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApplicationApi } from '../api.service';
import { Application, STATUSES, errorText, statusLabel } from '../models';

@Component({
  selector: 'app-application-list',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-head">
      <h1>Your applications</h1>
      <p class="muted">{{ apps().length }} shown</p>
    </div>

    <div class="toolbar glass">
      <input type="search" placeholder="Search company, role, or job description"
             [ngModel]="search" (ngModelChange)="search = $event; load()" />
      <select [ngModel]="status" (ngModelChange)="status = $event; load()">
        <option [ngValue]="null">All statuses</option>
        @for (s of statuses; track s.value) { <option [ngValue]="s.value">{{ s.label }}</option> }
      </select>
    </div>

    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (apps().length === 0) {
      <div class="empty glass">No applications yet. Add your first one.</div>
    } @else {
      <div class="cards">
        @for (a of apps(); track a.id) {
          <a class="app-card glass" [routerLink]="['/applications', a.id]">
            <div class="card-top">
              <div>
                <h3>{{ a.company }}</h3>
                <p class="muted">{{ a.role }}</p>
              </div>
              <span class="badge" [class]="'badge s' + a.status">{{ statusLabel(a.status) }}</span>
            </div>
            <div class="pills">
              <span class="pill">Exp: {{ a.yearsOfExperience || '—' }}</span>
              <span class="pill">Expected: {{ a.expectedSalary || '—' }}</span>
            </div>
            <div class="card-foot">
              Applied {{ a.appliedOn }}
              @if (a.followUpOn) { · follow-up {{ a.followUpOn }} }
            </div>
          </a>
        }
      </div>
    }
  `,
})
export class ApplicationListComponent implements OnInit {
  private api = inject(ApplicationApi);
  readonly statuses = STATUSES;
  readonly statusLabel = statusLabel;

  search = '';
  status: number | null = null;
  apps = signal<Application[]>([]);
  error = signal('');

  ngOnInit(): void { this.load(); }

  load(): void {
    this.api.list(this.search, this.status).subscribe({
      next: list => { this.apps.set(list); this.error.set(''); },
      error: err => this.error.set(errorText(err)),
    });
  }
}
