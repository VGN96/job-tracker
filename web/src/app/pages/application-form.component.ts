import { ChangeDetectorRef, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApplicationApi } from '../api.service';
import { NewApplication, errorText } from '../models';

@Component({
  selector: 'app-application-form',
  imports: [FormsModule, RouterLink],
  template: `
    <a class="back" [routerLink]="editId ? ['/applications', editId] : ['/']">← Back</a>
    <div class="page-head">
      <h1>{{ editId ? 'Edit application' : 'New application' }}</h1>
      <p class="muted">Experience and salary accept any text, such as "3-5 years" or "₹15-18 LPA".</p>
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }
    <form class="glass form-grid" (ngSubmit)="save()">
      <label>Company <input name="company" [(ngModel)]="form.company" required /></label>
      <label>Role <input name="role" [(ngModel)]="form.role" required /></label>
      <label>Applied on <input name="appliedOn" type="date" [(ngModel)]="form.appliedOn" required /></label>
      <label>Experience <input name="years" placeholder="e.g. 5 or 3-5 years" [(ngModel)]="form.yearsOfExperience" /></label>
      <label>Current salary <input name="current" placeholder="e.g. ₹12 LPA" [(ngModel)]="form.currentSalary" /></label>
      <label>Expected salary <input name="expected" placeholder="e.g. ₹15-18 LPA" [(ngModel)]="form.expectedSalary" /></label>
      <label class="wide">Job description
        <textarea name="jd" rows="7" [(ngModel)]="form.jobDescription"></textarea>
      </label>
      <label class="wide">What I submitted
        <textarea name="answers" rows="5" [(ngModel)]="form.submittedAnswers"></textarea>
      </label>
      <button type="submit" class="cta wide">{{ editId ? 'Save changes' : 'Save application' }}</button>
    </form>
  `,
})
export class ApplicationFormComponent implements OnInit {
  private api = inject(ApplicationApi);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);

  editId: string | null = null;
  error = signal('');
  form: NewApplication = {
    company: '',
    role: '',
    appliedOn: new Date().toISOString().slice(0, 10),
    jobDescription: '',
    submittedAnswers: '',
    yearsOfExperience: '',
    currentSalary: '',
    expectedSalary: '',
  };

  ngOnInit(): void {
    this.editId = this.route.snapshot.paramMap.get('id');
    if (!this.editId) return;

    this.api.get(this.editId).subscribe({
      next: a => {
        this.form = {
          company: a.company,
          role: a.role,
          appliedOn: a.appliedOn,
          jobDescription: a.jobDescription ?? '',
          submittedAnswers: a.submittedAnswers ?? '',
          yearsOfExperience: a.yearsOfExperience ?? '',
          currentSalary: a.currentSalary ?? '',
          expectedSalary: a.expectedSalary ?? '',
        };
        this.cdr.detectChanges();
      },
      error: err => {
        this.error.set(errorText(err));
        this.cdr.detectChanges();
      },
    });
  }

  save(): void {
    const body: NewApplication = {
      company: this.form.company,
      role: this.form.role,
      appliedOn: this.form.appliedOn,
      jobDescription: this.form.jobDescription || null,
      submittedAnswers: this.form.submittedAnswers || null,
      yearsOfExperience: this.form.yearsOfExperience || null,
      currentSalary: this.form.currentSalary || null,
      expectedSalary: this.form.expectedSalary || null,
    };
    const request = this.editId
      ? this.api.update(this.editId, body)
      : this.api.create(body);

    request.subscribe({
      next: saved => this.router.navigate(['/applications', saved.id]),
      error: err => this.error.set(errorText(err)),
    });
  }
}
