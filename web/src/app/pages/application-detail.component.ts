import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { ApplicationApi } from '../api.service';
import { CollapsibleTextComponent } from '../shared/collapsible-text/collapsible-text.component';
import { Application, STATUSES, errorText, statusLabel } from '../models';

@Component({
  selector: 'app-application-detail',
  imports: [FormsModule, RouterLink, DatePipe, CollapsibleTextComponent],
  templateUrl: './application-detail.component.html',
  styleUrl: './application-detail.component.scss',
})
export class ApplicationDetailComponent implements OnInit {
  private api = inject(ApplicationApi);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  readonly statuses = STATUSES;
  readonly statusLabel = statusLabel;

  app = signal<Application | null>(null);
  error = signal('');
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
