import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { SubjectService } from '../services/subject.service';
import { WorkService } from '../services/work.service';
import { SubjectItem } from '../models/subject';
import { WorkItem } from '../models/work';

@Component({
  selector: 'app-subject-detail',
  imports: [RouterLink],
  templateUrl: './subject-detail.html',
  styleUrl: './subject-detail.css'
})
export class SubjectDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly subjectService = inject(SubjectService);
  private readonly workService = inject(WorkService);

  subjectId = 0;
  subject: SubjectItem | null = null;
  works: WorkItem[] = [];
  error: string | null = null;

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));

    this.subjectService.getById(this.subjectId).subscribe({
      next: (s) => {
        this.subject = s;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить предмет';
      }
    });

    this.loadWorks();
  }

  loadWorks(): void {
    this.workService.getBySubject(this.subjectId).subscribe({
      next: (items) => {
        this.works = items;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить задания';
      }
    });
  }

  removeWork(item: WorkItem): void {
    if (!confirm(`Delete work "${item.title}"?`)) {
      return;
    }

    this.workService.delete(item.id).subscribe({
      next: () => this.loadWorks(),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось удалить задание';
      }
    });
  }
}
