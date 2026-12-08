import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { WorkKeyFieldValueService } from '../services/work-key-field-value.service';
import { StudentKeyFieldValues, KeyFieldValueInput } from '../models/work-key-field-value';

@Component({
  selector: 'app-key-field-values-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './key-field-values-form.html',
  styleUrl: './key-field-values-form.css'
})
export class KeyFieldValuesForm implements OnInit {
  private readonly service = inject(WorkKeyFieldValueService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  subjectId = 0;
  workId = 0;
  studentId = 0;

  student: StudentKeyFieldValues | null = null;
  loading = true;
  saving = false;
  error: string | null = null;

  form = new FormGroup({});

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));
    this.workId = Number(this.route.snapshot.paramMap.get('workId'));
    this.studentId = Number(this.route.snapshot.paramMap.get('studentId'));

    this.service.getForStudent(this.workId, this.studentId).subscribe({
      next: (s) => {
        this.student = s;
        for (const v of s.values) {
          this.form.addControl(String(v.keyFieldId), new FormControl(v.value ?? '', { nonNullable: true }));
        }
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить значения';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (!this.student) {
      return;
    }

    const raw = this.form.getRawValue() as Record<string, string>;
    const inputs: KeyFieldValueInput[] = this.student.values.map((v) => ({
      keyFieldId: v.keyFieldId,
      value: (raw[String(v.keyFieldId)] ?? '').trim() || null
    }));

    this.saving = true;
    this.error = null;

    this.service.saveForStudent(this.workId, this.studentId, inputs).subscribe({
      next: () => {
        this.saving = false;
        this.router.navigate(['/subjects', this.subjectId, 'works', this.workId]);
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось сохранить значения';
        this.saving = false;
      }
    });
  }
}
