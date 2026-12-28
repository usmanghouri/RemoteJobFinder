export interface Job {
  id: string;
  title: string;
  company: string;
  companyLogo?: string | null;
  location: string;
  url: string;
  tags: string[];
  postedAt?: string | null;
  salary?: string | null;
  source: string;
  description: string;
}