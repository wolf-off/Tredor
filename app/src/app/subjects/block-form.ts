import { Component, inject, OnInit } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { RequiredBlockService } from '../services/required-block.service';
import { BlockType, RequiredBlockItem, RequiredBlockUpsert } from '../models/required-block';

@Component({
  selector: 'app-block-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './block-form.html',
  styleUrl: './block-form.css'
})
export class BlockForm implements OnInit {
  private readonly service = inject(RequiredBlockService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  subjectId = 0;
  workId = 0;
  private blockId: number | null = null;

  isEdit = false;
  loading = false;
  error: string | null = null;

  form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    blockType: new FormControl<BlockType>('text', { nonNullable: true, validators: [Validators.required] }),
    language: new FormControl(''),
    isRequired: new FormControl<boolean>(true, { nonNullable: true }),
    isUnique: new FormControl<boolean>(true, { nonNullable: true }),
    comment: new FormControl('')
  });

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));
    this.workId = Number(this.route.snapshot.paramMap.get('workId'));

    const blockId = this.route.snapshot.paramMap.get('blockId');
    if (!blockId) {
      return;
    }

    this.blockId = Number(blockId);
    this.isEdit = true;
    this.loading = true;

    this.service.getById(this.blockId).subscribe({
      next: (b) => {
        this.form.patchValue({
          name: b.name,
          blockType: b.blockType,
          language: b.language ?? '',
          isRequired: b.isRequired,
          isUnique: b.isUnique,
          comment: b.comment ?? ''
        });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить артефакт';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      return;
    }

    const value = this.form.value;
    const blockType = value.blockType ?? 'text';

    if (blockType === 'code' && !(value.language ?? '').trim()) {
      this.error = 'Для артефакта типа code укажите язык.';
      return;
    }

    const payload: RequiredBlockUpsert = {
      name: (value.name ?? '').trim(),
      blockType,
      language: blockType === 'code' ? (value.language ?? '').trim() || null : null,
      isRequired: value.isRequired ?? true,
      isUnique: value.isUnique ?? true,
      comment: value.comment?.trim() || null
    };

    const request: Observable<RequiredBlockItem | void> = this.blockId === null
      ? this.service.create(this.workId, payload)
      : this.service.update(this.blockId, payload);

    request.subscribe({
      next: () => this.router.navigate(['/subjects', this.subjectId, 'works', this.workId]),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось сохранить артефакт';
      }
    });
  }
}
