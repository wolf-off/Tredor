import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { SubjectService } from '../services/subject.service';
import { SubjectStudentsService } from '../services/subject-students.service';
import { SubjectItem } from '../models/subject';
import { SubjectStudent } from '../models/student';

@Component({
  selector: 'app-subject-students',
  imports: [RouterLink, FormsModule],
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

  importText = '';
  importing = false;
  importResult: string | null = null;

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

  importStudents(): void {
    if (!this.importText.trim()) {
      return;
    }

    this.importing = true;
    this.importResult = null;
    this.error = null;

    this.service.importStudents(this.subjectId, this.importText).subscribe({
      next: (result) => {
        this.importing = false;
        this.importResult = `Imported ${result.imported} student(s)`;
        if (result.errors.length) {
          this.importResult += `; skipped: ${result.errors.join(', ')}`;
        }
        this.importText = '';
        this.load();
      },
      error: (err) => {
        this.importing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Failed to import students';
      }
    });
  }

  remove(item: SubjectStudent): void {
    const name = item.fullName ?? item.email ?? 'student';
    if (!confirm(`Remove "${name}" from this subject?`)) {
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
