import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { WorkKeyFieldService } from '../services/work-key-field.service';
import { WorkKeyFieldItem, WorkKeyFieldUpsert } from '../models/work-key-field';

@Component({
  selector: 'app-key-field-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './key-field-form.html',
  styleUrl: './key-field-form.css'
})
export class KeyFieldForm implements OnInit {
  private readonly service = inject(WorkKeyFieldService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  subjectId = 0;
  workId = 0;
  private keyFieldId: number | null = null;

  isEdit = false;
  loading = false;
  error: string | null = null;

  form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[a-zA-Z_][a-zA-Z0-9_]*$/)] }),
    description: new FormControl(''),
    sortOrder: new FormControl<number>(0, { nonNullable: true })
  });

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));
    this.workId = Number(this.route.snapshot.paramMap.get('workId'));

    const keyFieldId = this.route.snapshot.paramMap.get('keyFieldId');
    if (!keyFieldId) {
      return;
    }

    this.keyFieldId = Number(keyFieldId);
    this.isEdit = true;
    this.loading = true;

    this.service.getById(this.keyFieldId).subscribe({
      next: (f) => {
        this.form.patchValue({
          name: f.name,
          description: f.description ?? '',
          sortOrder: f.sortOrder
        });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load parameter';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }

    const value = this.form.value;
    const payload: WorkKeyFieldUpsert = {
      name: (value.name ?? '').trim(),
      description: value.description?.trim() || null,
      sortOrder: value.sortOrder ?? 0
    };

    const request: Observable<WorkKeyFieldItem | void> = this.keyFieldId === null
      ? this.service.create(this.workId, payload)
      : this.service.update(this.keyFieldId, payload);

    request.subscribe({
      next: () => this.router.navigate(['/subjects', this.subjectId, 'works', this.workId]),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to save parameter';
      }
    });
  }
}
