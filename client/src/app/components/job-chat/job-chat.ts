import { Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChatTurn, JobFilters, JobMatch } from '../../models/chat';
import { Job } from '../../models/job';
import { ChatService } from '../../services/chat.service';
import { CvState } from '../../services/cv-state';
import { CoverLetterPanel } from '../cover-letter-panel/cover-letter-panel';
import { JobCard } from '../job-card/job-card';

interface ChatMessage {
  role: 'user' | 'assistant';
  text: string;
  jobs?: JobMatch[];
  suggestions?: string[];
  local?: boolean;   // messages created in the browser, not sent as history
}

const STARTERS = ['Mid-level .NET developer', 'Senior Angular developer', 'Junior full-stack developer'];

function welcome(): ChatMessage {
  return {
    role: 'assistant',
    text: 'Hi! Tell me what kind of remote job you are looking for, for example "I am searching for a mid level .NET developer role".',
    suggestions: STARTERS,
    local: true,
  };
}

@Component({
  selector: 'app-job-chat',
  imports: [FormsModule, JobCard, CoverLetterPanel],
  templateUrl: './job-chat.html',
  styleUrl: './job-chat.css',
})
export class JobChat {
  private api = inject(ChatService);
  private cv = inject(CvState);

  draft = '';

  messages = signal<ChatMessage[]>([welcome()]);
  filters = signal<JobFilters | null>(null);
  loading = signal(false);
  error = signal('');
  selectedJob = signal<Job | null>(null);

  scrollBox = viewChild<ElementRef<HTMLElement>>('scrollBox');

  filterChips = computed(() => {
    const f = this.filters();
    if (!f) return [];

    const chips: string[] = [];
    if (f.roles.length) chips.push(`Role: ${f.roles.join(', ')}`);
    if (f.level) chips.push(`Level: ${f.level}`);
    if (f.skills.length) chips.push(`Skills: ${f.skills.slice(0, 5).join(', ')}`);
    if (f.region) chips.push(`Region: ${f.region}`);
    if (f.salaryRequired) chips.push('Salary shown');
    if (f.exclude.length) chips.push(`Excluding: ${f.exclude.join(', ')}`);
    return chips;
  });

  send(text?: string) {
    const message = (text ?? this.draft).trim();
    if (message.length < 2 || this.loading()) return;

    const history = this.buildHistory();   // before adding the new message

    this.draft = '';
    this.error.set('');
    this.messages.update((m) => [...m, { role: 'user', text: message }]);
    this.loading.set(true);
    this.scrollDown();

    this.api
      .send({ message, history, filters: this.filters(), profile: this.cv.profile() })
      .subscribe({
        next: (res) => {
          this.filters.set(res.filters);
          this.messages.update((m) => [
            ...m,
            {
              role: 'assistant',
              text: res.reply,
              jobs: res.jobs,
              suggestions: res.suggestions,
            },
          ]);
          this.loading.set(false);
          this.scrollDown();
        },
        error: (err) => {
          // remove the failed message and give it back to the user to resend
          this.messages.update((m) => m.slice(0, -1));
          this.draft = message;
          this.error.set(err.error?.message ?? 'Something went wrong. Please try again.');
          this.loading.set(false);
        },
      });
  }

  newSearch() {
    this.filters.set(null);
    this.messages.set([welcome()]);
    this.error.set('');
    this.draft = '';
  }

  private buildHistory(): ChatTurn[] {
    return this.messages()
      .filter((m) => !m.local)
      .slice(-6)
      .map((m) => ({ role: m.role, text: m.text }));
  }

  private scrollDown() {
    setTimeout(() => {
      const el = this.scrollBox()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}