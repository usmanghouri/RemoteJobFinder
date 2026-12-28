import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { InterviewReport, InterviewTurn } from '../../models/interview';
import { CvState } from '../../services/cv-state';
import { InterviewService } from '../../services/interview.service';

type Stage = 'setup' | 'chat' | 'report';

@Component({
  selector: 'app-interview',
  imports: [FormsModule],
  templateUrl: './interview.html',
  styleUrl: './interview.css',
})
export class Interview {
  private api = inject(InterviewService);
  cv = inject(CvState);

  role = '';
  level = 'junior';
  useCv = false;
  answer = '';

  stage = signal<Stage>('setup');
  history = signal<InterviewTurn[]>([]);
  questionNumber = signal(0);
  totalQuestions = signal(5);
  loading = signal(false);
  downloading = signal(false);
  error = signal('');
  report = signal<InterviewReport | null>(null);

  private lastAction: 'next' | 'report' = 'next';

  answeredCount = computed(() => this.history().filter((t) => t.speaker === 'candidate').length);

  canAnswer = computed(() => {
    const h = this.history();
    return h.length > 0 && h[h.length - 1].speaker === 'interviewer';
  });

  start() {
    if (!this.role.trim()) {
      this.error.set('Please enter the role you are practising for.');
      return;
    }

    this.error.set('');
    this.history.set([]);
    this.report.set(null);
    this.answer = '';
    this.questionNumber.set(0);
    this.stage.set('chat');
    this.fetchNext();
  }

  send() {
    const text = this.answer.trim();
    if (!text || this.loading() || !this.canAnswer()) return;

    this.history.update((h) => [...h, { speaker: 'candidate', text }]);
    this.answer = '';
    this.fetchNext();
  }

  finish() {
    if (this.answeredCount() === 0) {
      this.error.set('Answer at least one question first.');
      return;
    }

    this.lastAction = 'report';
    this.loading.set(true);
    this.error.set('');

    this.api
      .report({ role: this.role.trim(), level: this.level, history: this.history() })
      .subscribe({
        next: (r) => {
          this.report.set(r);
          this.stage.set('report');
          this.loading.set(false);
        },
        error: (err) => this.fail(err),
      });
  }

  retry() {
    if (this.lastAction === 'report') this.finish();
    else this.fetchNext();
  }

  downloadPdf() {
    const r = this.report();
    if (!r) return;

    this.downloading.set(true);
    this.api.pdf(r).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = 'interview-report.pdf';
        a.click();
        URL.revokeObjectURL(url);
        this.downloading.set(false);
      },
      error: () => {
        this.error.set('Could not create the PDF. Please try again.');
        this.downloading.set(false);
      },
    });
  }

  newInterview() {
    this.stage.set('setup');
    this.history.set([]);
    this.report.set(null);
    this.error.set('');
  }

  scoreClass(score: number): string {
    if (score >= 75) return 'good';
    if (score >= 50) return 'ok';
    return 'low';
  }

  private fetchNext() {
    this.lastAction = 'next';
    this.loading.set(true);
    this.error.set('');

    this.api
      .next({
        role: this.role.trim(),
        level: this.level,
        cvText: this.useCv && this.cv.cvText().trim() ? this.cv.cvText() : null,
        history: this.history(),
      })
      .subscribe({
        next: (res) => {
          this.totalQuestions.set(res.totalQuestions);

          if (res.finished || !res.question) {
            this.loading.set(false);
            this.finish();
            return;
          }

          this.questionNumber.set(res.questionNumber);
          this.history.update((h) => [...h, { speaker: 'interviewer', text: res.question! }]);
          this.loading.set(false);
        },
        error: (err) => this.fail(err),
      });
  }

  private fail(err: any) {
    this.error.set(err.error?.message ?? 'Something went wrong. Please try again.');
    this.loading.set(false);
  }
}