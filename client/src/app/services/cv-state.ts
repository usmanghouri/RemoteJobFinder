// import { Injectable, signal } from '@angular/core';

// @Injectable({ providedIn: 'root' })
// export class CvState {
//   cvText = signal('');
// }
import { Injectable, signal } from '@angular/core';
import { CandidateProfile } from '../models/chat';

@Injectable({ providedIn: 'root' })
export class CvState {
  cvText = signal('');
  profile = signal<CandidateProfile | null>(null);
}