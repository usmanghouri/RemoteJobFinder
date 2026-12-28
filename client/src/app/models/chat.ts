import { Job } from './job';

export interface JobFilters {
  roles: string[];
  level?: string | null;
  skills: string[];
  keywords: string[];
  exclude: string[];
  region?: string | null;
  salaryRequired: boolean;
}

export interface CandidateProfile {
  skills: string[];
  titles: string[];
  yearsExperience?: number | null;
  level?: string | null;
}

export interface JobMatch {
  job: Job;
  matchScore: number;
  reasons: string[];
}

export interface ChatTurn {
  role: 'user' | 'assistant';
  text: string;
}

export interface ChatRequest {
  message: string;
  history: ChatTurn[];
  filters: JobFilters | null;
  profile: CandidateProfile | null;
}

export interface ChatResponse {
  reply: string;
  filters: JobFilters;
  jobs: JobMatch[];
  totalMatches: number;
  suggestions: string[];
  searched: boolean;
}