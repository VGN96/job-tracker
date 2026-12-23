export const STATUSES = [
  { value: 0, label: 'Applied' }, { value: 1, label: 'Viewed' },
  { value: 2, label: 'Screening' }, { value: 3, label: 'Interview' },
  { value: 4, label: 'Offer' }, { value: 5, label: 'Rejected' },
  { value: 6, label: 'Ghosted' }, { value: 7, label: 'Withdrawn' },
];

export function statusLabel(v: number): string {
  return STATUSES.find(s => s.value === v)?.label ?? 'Unknown';
}

export function errorText(err: unknown): string {
  const e = err as { error?: { error?: string } };
  return e?.error?.error ?? 'Could not reach the API. Is it running on port 5080?';
}

export interface StatusChange { status: number; changedAtUtc: string; }

export interface Application {
  id: string;
  company: string;
  role: string;
  appliedOn: string;
  jobDescription: string | null;
  submittedAnswers: string | null;
  yearsOfExperience: string | null;
  currentSalary: string | null;
  expectedSalary: string | null;
  status: number;
  followUpOn: string | null;
  isOpen: boolean;
  history: StatusChange[];
}

export interface NewApplication {
  company: string;
  role: string;
  appliedOn: string;
  jobDescription: string | null;
  submittedAnswers: string | null;
  yearsOfExperience: string | null;
  currentSalary: string | null;
  expectedSalary: string | null;
}
