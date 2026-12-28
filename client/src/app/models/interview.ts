export interface InterviewTurn {
  speaker: 'interviewer' | 'candidate';
  text: string;
}

export interface InterviewNextRequest {
  role: string;
  level: string;
  cvText: string | null;
  history: InterviewTurn[];
}

export interface InterviewNextResponse {
  question: string | null;
  questionNumber: number;
  totalQuestions: number;
  finished: boolean;
}

export interface InterviewReportRequest {
  role: string;
  level: string;
  history: InterviewTurn[];
}

export interface InterviewQuestionFeedback {
  number: number;
  question: string;
  answer: string;
  score: number;
  feedback: string;
  tip: string;
}

export interface InterviewReport {
  role: string;
  level: string;
  score: number;
  summary: string;
  strengths: string[];
  improvements: string[];
  questions: InterviewQuestionFeedback[];
  generatedAt: string;
}