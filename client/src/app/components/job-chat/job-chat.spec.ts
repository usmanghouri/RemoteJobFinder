import { ComponentFixture, TestBed } from '@angular/core/testing';

import { JobChat } from './job-chat';

describe('JobChat', () => {
  let component: JobChat;
  let fixture: ComponentFixture<JobChat>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [JobChat],
    }).compileComponents();

    fixture = TestBed.createComponent(JobChat);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
