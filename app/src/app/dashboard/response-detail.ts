import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { ResponseService } from '../services/response.service';
import { ResponseDetail } from '../models/response';

@Component({
  selector: 'app-response-detail',
  imports: [RouterLink, ReactiveFormsModule, DatePipe],
  templateUrl: './response-detail.html',
  styleUrl: './response-detail.css'
})
export class ResponseDetailComponent implements OnInit {
  private readonly service = inject(ResponseService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  response: ResponseDetail | null = null;
  loading = true;
  saving = false;
  error: string | null = null;

  form = new FormGroup({
    remarks: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    notes: new FormControl('')
  });

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.service.getById(id).subscribe({
      next: (r) => {
        this.response = r;
        this.form.patchValue({ remarks: r.remarks ?? '', notes: r.notes ?? '' });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить ответ';
        this.loading = false;
      }
    });
  }

  submit(): void {
    if (!this.response || this.form.invalid) {
      return;
    }

    const value = this.form.value;
    this.saving = true;
    this.error = null;

    this.service.reply(this.response.id, {
      remarks: (value.remarks ?? '').trim(),
      notes: value.notes?.trim() || null
    }).subscribe({
      next: () => {
        this.saving = false;
        this.router.navigate(['/']);
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось отправить ответ';
        this.saving = false;
      }
    });
  }
}
