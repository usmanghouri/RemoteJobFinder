import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Job } from '../../models/job';
import { AiService } from '../../services/ai.service';
import { CvState } from '../../services/cv-state';

@Component({
  selector: 'app-cover-letter-panel',
  imports: [FormsModule],
  templateUrl: './cover-letter-panel.html',
  styleUrl: './cover-letter-panel.css',
})
export class CoverLetterPanel {
  private ai = inject(AiService);
  cv = inject(CvState);

  job = input.required<Job>();
  closed = output<void>();

  tone = 'professional';
  loading = signal(false);
  error = signal('');
  letter = signal('');
  copied = signal(false);

  generate() {
    if (this.cv.cvText().trim().length < 50) {
      this.error.set('Please paste your CV text first (at least a few lines).');
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.letter.set('');

    const job = this.job();
    this.ai
      .generateCoverLetter({
        jobTitle: job.title,
        company: job.company,
        jobDescription: job.description || `${job.title} at ${job.company}`,
        cvText: this.cv.cvText(),
        tone: this.tone,
      })
      .subscribe({
        next: (res) => {
          this.letter.set(res.coverLetter);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err.error?.message ?? 'Something went wrong. Please try again.');
          this.loading.set(false);
        },
      });
  }

  async copy() {
    await navigator.clipboard.writeText(this.letter());
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 2000);
  }
}