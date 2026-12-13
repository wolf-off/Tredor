import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { SubjectService } from '../services/subject.service';
import { SubjectItem, SubjectUpsert } from '../models/subject';

@Component({
  selector: 'app-subject-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './subject-form.html',
  styleUrl: './subject-form.css'
})
export class SubjectForm implements OnInit {
  private readonly service = inject(SubjectService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  private subjectId: number | null = null;

  isEdit = false;
  loading = false;
  error: string | null = null;

  form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    folder: new FormControl(''),
    sync: new FormControl<boolean>(false, { nonNullable: true }),
    description: new FormControl('')
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      return;
    }

    this.subjectId = Number(id);
    this.isEdit = true;
    this.loading = true;

    this.service.getById(this.subjectId).subscribe({
      next: (item) => {
        this.form.patchValue({
          name: item.name,
          folder: item.folder ?? '',
          sync: item.sync ?? false,
          description: item.description ?? ''
        });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.message ?? 'Не удалось загрузить предмет';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }

    const value = this.form.value;
    const payload: SubjectUpsert = {
      name: (value.name ?? '').trim(),
      folder: value.folder?.trim() || null,
      sync: value.sync ?? false,
      description: value.description?.trim() || null
    };

    const request: Observable<SubjectItem | void> = this.subjectId === null
      ? this.service.create(payload)
      : this.service.update(this.subjectId, payload);

    request.subscribe({
      next: () => this.router.navigate(['/subjects']),
      error: (err) => {
        this.error = err?.message ?? 'Не удалось сохранить предмет';
      }
    });
  }
}
