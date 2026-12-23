import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApplicationApi } from '../api.service';
import { Application, STATUSES, errorText, statusLabel } from '../models';

@Component({
  selector: 'app-application-detail',
  imports: [FormsModule, RouterLink, DatePipe],
  template: `
    <a routerLink="/" class="back">← All applications</a>
    @if (app(); as a) {
      <div class="hero glass">
        <div>
          <h1>{{ a.company }}</h1>
          <p class="muted">{{ a.role }} · applied {{ a.appliedOn }}</p>
        </div>
        <div class="hero-actions">
          <span class="badge" [class]="'badge s' + a.status">{{ statusLabel(a.status) }}</span>
          <a class="edit-btn" [routerLink]="['/applications', a.id, 'edit']">Edit</a>
          <button class="danger" (click)="remove()">Delete</button>
        </div>
      </div>

      @if (error()) { <p class="error">{{ error() }}</p> }

      <div class="stats">
        <div class="stat glass"><span>Experience</span><strong>{{ a.yearsOfExperience || '—' }}</strong></div>
        <div class="stat glass"><span>Current salary</span><strong>{{ a.currentSalary || '—' }}</strong></div>
        <div class="stat glass"><span>Expected salary</span><strong>{{ a.expectedSalary || '—' }}</strong></div>
      </div>

      <div class="two-col">
        <section class="glass">
          <h2>Update status</h2>
          <div class="row">
            <select [ngModel]="newStatus" (ngModelChange)="newStatus = $event">
              @for (s of statuses; track s.value) { <option [ngValue]="s.value">{{ s.label }}</option> }
            </select>
            <button class="cta" (click)="changeStatus()">Update</button>
          </div>
          <h2>Follow-up</h2>
          <p class="muted">Current: {{ a.followUpOn ?? 'not set' }}</p>
          <div class="row">
            <input type="date" [ngModel]="followUp" (ngModelChange)="followUp = $event" />
            <button class="cta" (click)="scheduleFollowUp()">Set</button>
          </div>
        </section>

        <section class="glass">
          <h2>Timeline</h2>
          <ol class="timeline">
            @for (h of a.history; track h.changedAtUtc) {
              <li>
                <span class="dot" [class]="'dot s' + h.status"></span>
                <div>
                  <strong>{{ statusLabel(h.status) }}</strong><br />
                  <small class="muted">{{ h.changedAtUtc | date: 'medium' }}</small>
                </div>
              </li>
            }
          </ol>
        </section>
      </div>

      <div class="two-col">
        <section class="glass">
          <h2>Job description</h2>
          <pre [class.clamp]="!jdOpen()">{{ a.jobDescription || 'Not saved' }}</pre>
          @if ((a.jobDescription?.length ?? 0) > 300) {
            <button class="link" (click)="jdOpen.set(!jdOpen())">{{ jdOpen() ? 'Show less' : 'Show more' }}</button>
          }
        </section>
        <section class="glass">
          <h2>What I submitted</h2>
          <pre [class.clamp]="!subOpen()">{{ a.submittedAnswers || 'Not saved' }}</pre>
          @if ((a.submittedAnswers?.length ?? 0) > 300) {
            <button class="link" (click)="subOpen.set(!subOpen())">{{ subOpen() ? 'Show less' : 'Show more' }}</button>
          }
        </section>
      </div>
    } @else if (error()) {
      <p class="error">{{ error() }}</p>
    } @else {
      <p class="muted">Loading…</p>
    }
  `,
})
export class ApplicationDetailComponent implements OnInit {
  private api = inject(ApplicationApi);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  readonly statuses = STATUSES;
  readonly statusLabel = statusLabel;

  app = signal<Application | null>(null);
  error = signal('');
  jdOpen = signal(false);
  subOpen = signal(false);
  newStatus = 0;
  followUp = '';
  private id = '';

  ngOnInit(): void {
    this.id = this.route.snapshot.paramMap.get('id') ?? '';
    this.load();
  }

  load(): void {
    this.api.get(this.id).subscribe({
      next: a => { this.app.set(a); this.newStatus = a.status; },
      error: err => this.error.set(errorText(err)),
    });
  }

  changeStatus(): void {
    this.api.changeStatus(this.id, this.newStatus).subscribe({
      next: a => { this.app.set(a); this.error.set(''); },
      error: err => this.error.set(errorText(err)),
    });
  }

  scheduleFollowUp(): void {
    if (!this.followUp) { this.error.set('Pick a date first.'); return; }
    this.api.scheduleFollowUp(this.id, this.followUp).subscribe({
      next: a => { this.app.set(a); this.error.set(''); this.followUp = ''; },
      error: err => this.error.set(errorText(err)),
    });
  }

  remove(): void {
    const company = this.app()?.company ?? 'this application';
    if (!window.confirm(`Delete ${company}? This cannot be undone.`)) return;
    this.api.delete(this.id).subscribe({
      next: () => this.router.navigate(['/']),
      error: err => this.error.set(errorText(err)),
    });
  }
}
