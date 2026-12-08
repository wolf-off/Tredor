import { Component, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { SubjectService } from '../services/subject.service';
import { SubjectItem } from '../models/subject';

@Component({
  selector: 'app-subject-list',
  imports: [RouterLink, DatePipe],
  templateUrl: './subject-list.html',
  styleUrl: './subject-list.css'
})
export class SubjectList implements OnInit {
  private readonly service = inject(SubjectService);

  subjects: SubjectItem[] = [];
  loading = false;
  error: string | null = null;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;

    this.service.getAll().subscribe({
      next: (items) => {
        this.subjects = items;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.message ?? 'Не удалось загрузить предметы';
        this.loading = false;
      }
    });
  }

  remove(item: SubjectItem): void {
    if (!confirm(`Delete subject "${item.name}"?`)) {
      return;
    }

    this.service.delete(item.id).subscribe({
      next: () => this.load(),
      error: (err) => {
        this.error = err?.message ?? 'Не удалось удалить предмет';
      }
    });
  }
}
