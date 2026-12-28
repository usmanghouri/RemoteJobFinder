import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CvReviewResult } from '../../models/cv';
import { CvState } from '../../services/cv-state';
import { CvService } from '../../services/cv.service';

@Component({
  selector: 'app-cv-review',
  imports: [FormsModule],
  templateUrl: './cv-review.html',
  styleUrl: './cv-review.css',
})
export class CvReview {
  private cvService = inject(CvService);
  cv = inject(CvState);

  targetRole = '';
  fileName = signal('');
  notice = signal('');
  error = signal('');
  uploading = signal(false);
  reviewing = signal(false);
  result = signal<CvReviewResult | null>(null);

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.error.set('');
    this.notice.set('');
    this.uploading.set(true);

    this.cvService.upload(file).subscribe({
      next: (res) => {
        this.cv.cvText.set(res.text);
        this.fileName.set(res.fileName);
        this.notice.set(res.truncated ? 'Your CV was long, so only the first part was used.' : '');
        this.uploading.set(false);
        input.value = '';
      },
      error: (err) => {
        this.error.set(err.error?.message ?? 'Upload failed. Please try again.');
        this.uploading.set(false);
        input.value = '';
      },
    });
  }

  review() {
    if (this.cv.cvText().trim().length < 50) {
      this.error.set('Please upload or paste your CV first (at least a few lines).');
      return;
    }

    this.error.set('');
    this.result.set(null);
    this.reviewing.set(true);

    this.cvService.review(this.cv.cvText(), this.targetRole).subscribe({
      next: (res) => {
        this.result.set(res);
        this.reviewing.set(false);
      },
      error: (err) => {
        this.error.set(err.error?.message ?? 'Something went wrong. Please try again.');
        this.reviewing.set(false);
      },
    });
  }

  scoreClass(score: number): string {
    if (score >= 75) return 'good';
    if (score >= 50) return 'ok';
    return 'low';
  }
}