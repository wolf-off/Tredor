import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { DomSanitizer, SafeResourceUrl, SafeUrl } from '@angular/platform-browser';
import { ResponseService } from '../services/response.service';
import { ResponseDetail, ResponseEmail } from '../models/response';

interface AttachmentModal {
  fileName: string;
  contentType: string;
  url: string;
}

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
  private readonly sanitizer = inject(DomSanitizer);

  response: ResponseDetail | null = null;
  email: ResponseEmail | null = null;
  agentRemarks: string | null = null;
  loading = true;
  saving = false;
  processing = false;
  error: string | null = null;

  attachmentModal: AttachmentModal | null = null;
  attachmentText: string | null = null;

  form = new FormGroup({
    remarks: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    notes: new FormControl('')
  });

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.service.getById(id).subscribe({
      next: (r) => {
        this.response = r;
        this.agentRemarks = r.agentRemarks ?? null;
        this.form.patchValue({ remarks: r.remarks ?? '', notes: r.notes ?? '' });
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить ответ';
        this.loading = false;
      }
    });

    this.service.getEmail(id).subscribe({
      next: (e) => {
        this.email = e;
      },
      error: () => {
        this.email = null;
      }
    });
  }

  openAttachment(index: number): void {
    if (!this.response || !this.email) {
      return;
    }

    const attachment = this.email.attachments[index];
    if (!attachment) {
      return;
    }

    const url = this.service.getAttachmentUrl(this.response.id, index);
    this.attachmentModal = { fileName: attachment.fileName, contentType: attachment.contentType, url };
    this.attachmentText = null;

    if (this.isText(attachment.contentType)) {
      this.service.getAttachmentText(this.response.id, index).subscribe({
        next: (text) => {
          this.attachmentText = text;
        },
        error: () => {
          this.attachmentText = 'Не удалось загрузить содержимое.';
        }
      });
    }
  }

  closeAttachment(): void {
    this.attachmentModal = null;
    this.attachmentText = null;
  }

  isImage(contentType: string): boolean {
    return contentType.startsWith('image/');
  }

  isPdf(contentType: string): boolean {
    return contentType === 'application/pdf';
  }

  isText(contentType: string): boolean {
    return contentType.startsWith('text/')
      || contentType.includes('json')
      || contentType.includes('xml')
      || contentType.includes('javascript');
  }

  imageUrl(url: string): SafeUrl {
    return this.sanitizer.bypassSecurityTrustUrl(url);
  }

  resourceUrl(url: string): SafeResourceUrl {
    return this.sanitizer.bypassSecurityTrustResourceUrl(url);
  }

  process(): void {
    if (!this.response || this.processing) {
      return;
    }

    this.processing = true;
    this.error = null;

    this.service.process(this.response.id).subscribe({
      next: (result) => {
        this.processing = false;
        this.agentRemarks = result.agentRemarks;
      },
      error: (err) => {
        this.processing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось обработать ответ';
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
