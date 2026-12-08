import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { SubjectStudentsService } from '../services/subject-students.service';
import { EnrollStudent, StudentUpsert } from '../models/student';

@Component({
  selector: 'app-student-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './student-form.html',
  styleUrl: './student-form.css'
})
export class StudentForm implements OnInit {
  private readonly service = inject(SubjectStudentsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  subjectId = 0;
  private studentId: number | null = null;

  isEdit = false;
  loading = false;
  error: string | null = null;

  form = new FormGroup({
    fullName: new FormControl('', { nonNullable: true }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
    externalId: new FormControl(''),
    enrolledAt: new FormControl('')
  });

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));

    const studentId = this.route.snapshot.paramMap.get('studentId');
    if (!studentId) {
      return;
    }

    this.studentId = Number(studentId);
    this.isEdit = true;
    this.loading = true;

    this.service.getStudent(this.studentId).subscribe({
      next: (s) => {
        this.form.patchValue({
          fullName: s.fullName ?? '',
          email: s.email ?? '',
          externalId: s.externalId ?? ''
        });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить ученика';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }

    const value = this.form.value;

    if (this.studentId === null) {
      const payload: EnrollStudent = {
        fullName: (value.fullName ?? '').trim() || null,
        email: (value.email ?? '').trim() || null,
        externalId: value.externalId?.trim() || null,
        enrolledAt: value.enrolledAt?.trim() || null
      };

      this.service.enroll(this.subjectId, payload).subscribe({
        next: () => this.router.navigate(['/subjects', this.subjectId, 'students']),
        error: (err) => {
          this.error = err?.error?.message ?? err?.message ?? 'Не удалось добавить ученика';
        }
      });
      return;
    }

    const payload: StudentUpsert = {
      fullName: (value.fullName ?? '').trim() || null,
      email: (value.email ?? '').trim() || null,
      externalId: value.externalId?.trim() || null
    };

    this.service.updateStudent(this.studentId, payload).subscribe({
      next: () => this.router.navigate(['/subjects', this.subjectId, 'students']),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось сохранить ученика';
      }
    });
  }
}
