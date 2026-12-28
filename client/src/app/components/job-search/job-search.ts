// import { DatePipe } from '@angular/common';
// import { Component, inject, signal } from '@angular/core';
// import { FormsModule } from '@angular/forms';
// import { Job } from '../../models/job';
// import { JobService } from '../../services/job.service';
// import { CoverLetterPanel } from '../cover-letter-panel/cover-letter-panel';

// @Component({
//   selector: 'app-job-search',
//   imports: [FormsModule, DatePipe, CoverLetterPanel],
//   templateUrl: './job-search.html',
//   styleUrl: './job-search.css',
// })
// export class JobSearch {
//   private jobService = inject(JobService);

//   query = '';
//   category = '';

//   jobs = signal<Job[]>([]);
//   loading = signal(false);
//   error = signal('');
//   searched = signal(false);
//   selectedJob = signal<Job | null>(null);

//   categories = [
//     { value: '', label: 'All categories' },
//     { value: 'software-dev', label: 'Software Development' },
//     { value: 'devops', label: 'DevOps / Sysadmin' },
//     { value: 'data', label: 'Data' },
//     { value: 'design', label: 'Design' },
//     { value: 'product', label: 'Product' },
//     { value: 'qa', label: 'QA' },
//     { value: 'marketing', label: 'Marketing' },
//     { value: 'customer-support', label: 'Customer Support' },
//   ];

//   search() {
//     this.loading.set(true);
//     this.error.set('');

//     this.jobService.search(this.query, this.category).subscribe({
//       next: (jobs) => {
//         this.jobs.set(jobs);
//         this.searched.set(true);
//         this.loading.set(false);
//       },
//       error: () => {
//         this.error.set('Could not load jobs. Please try again.');
//         this.loading.set(false);
//       },
//     });
//   }
// }
import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Job } from '../../models/job';
import { JobService } from '../../services/job.service';
import { CoverLetterPanel } from '../cover-letter-panel/cover-letter-panel';

@Component({
  selector: 'app-job-search',
  imports: [FormsModule, DatePipe, CoverLetterPanel],
  templateUrl: './job-search.html',
  styleUrl: './job-search.css',
})
export class JobSearch {
  private jobService = inject(JobService);

  query = '';
  category = '';

  jobs = signal<Job[]>([]);
  loading = signal(false);
  error = signal('');
  searched = signal(false);
  selectedJob = signal<Job | null>(null);

  // ids of jobs whose logo failed to load
  brokenLogos = signal<Set<string>>(new Set());

  categories = [
    { value: '', label: 'All categories' },
    { value: 'software-dev', label: 'Software Development' },
    { value: 'devops', label: 'DevOps / Sysadmin' },
    { value: 'data', label: 'Data' },
    { value: 'design', label: 'Design' },
    { value: 'product', label: 'Product' },
    { value: 'qa', label: 'QA' },
    { value: 'marketing', label: 'Marketing' },
    { value: 'customer-support', label: 'Customer Support' },
  ];

  search() {
    this.loading.set(true);
    this.error.set('');

    this.jobService.search(this.query, this.category).subscribe({
      next: (jobs) => {
        this.jobs.set(jobs);
        this.searched.set(true);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load jobs. Please try again.');
        this.loading.set(false);
      },
    });
  }

  markLogoBroken(id: string) {
    this.brokenLogos.update((s) => new Set(s).add(id));
  }
}