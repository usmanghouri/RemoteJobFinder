export interface CvUploadResponse {
  fileName: string;
  text: string;
  characters: number;
  truncated: boolean;
}

export interface CvCategoryScore {
  name: string;
  score: number;
  comment: string;
}

export interface CvReviewResult {
  score: number;
  summary: string;
  strengths: string[];
  improvements: string[];
  categories: CvCategoryScore[];
}