import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { SubjectService } from '../services/subject.service';
import { SubjectStudentsService } from '../services/subject-students.service';
import { SubjectItem } from '../models/subject';
import { SubjectStudent } from '../models/student';

@Component({
  selector: 'app-subject-students',
  imports: [RouterLink],
  templateUrl: './subject-students.html',
  styleUrl: './subject-students.css'
})
export class SubjectStudents implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly subjectService = inject(SubjectService);
  private readonly service = inject(SubjectStudentsService);

  subjectId = 0;
  subject: SubjectItem | null = null;
  students: SubjectStudent[] = [];
  loading = true;
  error: string | null = null;

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));

    this.subjectService.getById(this.subjectId).subscribe({
      next: (s) => {
        this.subject = s;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load subject';
      }
    });

    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;

    this.service.getStudents(this.subjectId).subscribe({
      next: (items) => {
        this.students = items;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load students';
        this.loading = false;
      }
    });
  }

  remove(item: SubjectStudent): void {
    if (!confirm(`Remove "${item.fullName}" from this subject?`)) {
      return;
    }

    this.service.unenroll(this.subjectId, item.studentId).subscribe({
      next: () => this.load(),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to remove student';
      }
    });
  }
}
