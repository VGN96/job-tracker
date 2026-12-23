import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Application, NewApplication } from './models';

@Injectable({ providedIn: 'root' })
export class ApplicationApi {
  private http = inject(HttpClient);
  private readonly base = 'http://localhost:5080/api/applications';

  list(search: string, status: number | null): Observable<Application[]> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    if (status !== null) params = params.set('status', status);
    return this.http.get<Application[]>(this.base, { params });
  }
  get(id: string): Observable<Application> {
    return this.http.get<Application>(`${this.base}/${id}`);
  }
  create(body: NewApplication): Observable<Application> {
    return this.http.post<Application>(this.base, body);
  }
  update(id: string, body: NewApplication): Observable<Application> {
    return this.http.put<Application>(`${this.base}/${id}`, body);
  }
  changeStatus(id: string, status: number): Observable<Application> {
    return this.http.put<Application>(`${this.base}/${id}/status`, { status });
  }
  scheduleFollowUp(id: string, followUpOn: string): Observable<Application> {
    return this.http.put<Application>(`${this.base}/${id}/follow-up`, { followUpOn });
  }
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
