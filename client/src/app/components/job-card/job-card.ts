import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { Job } from '../../models/job';

@Component({
  selector: 'app-job-card',
  imports: [DatePipe],
  templateUrl: './job-card.html',
  styleUrl: './job-card.css',
})
export class JobCard {
  job = input.required<Job>();
  matchScore = input<number | null>(null);
  reasons = input<string[]>([]);
  letter = output<Job>();

  scoreClass(): string {
    const s = this.matchScore() ?? 0;
    return s >= 70 ? 'good' : s >= 45 ? 'ok' : 'low';
  }
}