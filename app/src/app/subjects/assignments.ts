import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { WorkKeyFieldValueService } from '../services/work-key-field-value.service';
import { KeyFieldValueMatrix, MatrixStudent } from '../models/work-key-field-value';

@Component({
  selector: 'app-assignments',
  imports: [RouterLink, FormsModule],
  templateUrl: './assignments.html',
  styleUrl: './assignments.css'
})
export class Assignments implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly valueService = inject(WorkKeyFieldValueService);

  subjectId = 0;
  workId = 0;
  matrix: KeyFieldValueMatrix | null = null;
  loading = true;
  error: string | null = null;

  showImport = false;
  importText = '';
  importing = false;
  importResult: string | null = null;

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));
    this.workId = Number(this.route.snapshot.paramMap.get('workId'));
    this.loadMatrix();
  }

  loadMatrix(): void {
    this.loading = true;
    this.error = null;

    this.valueService.getMatrix(this.workId).subscribe({
      next: (m) => {
        this.matrix = m;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить назначения';
        this.loading = false;
      }
    });
  }

  importValues(): void {
    if (!this.importText.trim()) {
      return;
    }

    this.importing = true;
    this.importResult = null;
    this.error = null;

    this.valueService.importValues(this.workId, this.importText).subscribe({
      next: (result) => {
        this.importing = false;
        if (result.errors.length) {
          this.error = `Импорт остановлен (ничего не импортировано): ${result.errors.join('; ')}`;
        } else {
          this.importResult = `Импортировано значений: ${result.imported}`;
        }
        this.importText = '';
        this.showImport = false;
        this.loadMatrix();
      },
      error: (err) => {
        this.importing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось импортировать значения';
      }
    });
  }

  getValue(student: MatrixStudent, keyFieldId: number): string {
    return student.values.find((v) => v.keyFieldId === keyFieldId)?.value ?? '';
  }
}
