import { Routes } from '@angular/router';
import { CvReview } from './components/cv-review/cv-review';
import { JobSearch } from './components/job-search/job-search';
import { Interview } from './components/interview/interview';
import { JobChat } from './components/job-chat/job-chat';

export const routes: Routes = [
  { path: '', component: JobSearch, title: 'Find jobs' },
  { path: 'cv', component: CvReview, title: 'CV review' },
  { path: 'interview', component: Interview, title: 'Mock interview' },
  { path: 'chat', component: JobChat, title: 'Job assistant' },
  { path: '**', redirectTo: '' },
];