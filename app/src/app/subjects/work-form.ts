import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { WorkService } from '../services/work.service';
import { WorkItem, WorkUpsert, WorkType } from '../models/work';

@Component({
  selector: 'app-work-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './work-form.html',
  styleUrl: './work-form.css'
})
export class WorkForm implements OnInit {
  private readonly service = inject(WorkService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  subjectId = 0;
  private workId: number | null = null;

  isEdit = false;
  loading = false;
  error: string | null = null;

  form = new FormGroup({
    type: new FormControl<WorkType>('homework', { nonNullable: true, validators: [Validators.required] }),
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    statement: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    howToCheck: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    dueAt: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    emailSubjectKeyword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    sync: new FormControl<boolean>(false, { nonNullable: true }),
    description: new FormControl('')
  });

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));

    const workId = this.route.snapshot.paramMap.get('workId');
    if (!workId) {
      return;
    }

    this.workId = Number(workId);
    this.isEdit = true;
    this.loading = true;

    this.service.getById(this.workId).subscribe({
      next: (w) => {
        this.form.patchValue({
          type: w.type,
          title: w.title,
          statement: w.statement,
          howToCheck: w.howToCheck,
          dueAt: w.dueAt,
          emailSubjectKeyword: w.emailSubjectKeyword,
          sync: w.sync ?? false,
          description: w.description ?? ''
        });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить задание';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }

    const value = this.form.value;
    const payload: WorkUpsert = {
      type: value.type ?? 'homework',
      title: (value.title ?? '').trim(),
      statement: value.statement ?? '',
      howToCheck: value.howToCheck ?? '',
      dueAt: value.dueAt ?? '',
      emailSubjectKeyword: (value.emailSubjectKeyword ?? '').trim(),
      sync: value.sync ?? false,
      description: value.description?.trim() || null
    };

    const request: Observable<WorkItem | void> = this.workId === null
      ? this.service.create(this.subjectId, payload)
      : this.service.update(this.workId, payload);

    request.subscribe({
      next: () => this.router.navigate(['/subjects', this.subjectId]),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось сохранить задание';
      }
    });
  }
}
