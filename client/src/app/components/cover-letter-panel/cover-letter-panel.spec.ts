import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CoverLetterPanel } from './cover-letter-panel';

describe('CoverLetterPanel', () => {
  let component: CoverLetterPanel;
  let fixture: ComponentFixture<CoverLetterPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CoverLetterPanel],
    }).compileComponents();

    fixture = TestBed.createComponent(CoverLetterPanel);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
