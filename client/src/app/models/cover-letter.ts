export interface CoverLetterRequest {
  jobTitle: string;
  company: string;
  jobDescription: string;
  cvText: string;
  tone?: string;
}

export interface CoverLetterResponse {
  coverLetter: string;
}