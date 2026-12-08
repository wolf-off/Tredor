import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { WorkService } from '../services/work.service';
import { WorkKeyFieldService } from '../services/work-key-field.service';
import { RequiredBlockService } from '../services/required-block.service';
import { WorkKeyFieldValueService } from '../services/work-key-field-value.service';
import { WorkItem } from '../models/work';
import { WorkKeyFieldItem } from '../models/work-key-field';
import { RequiredBlockItem } from '../models/required-block';
import { KeyFieldValueMatrix, MatrixStudent } from '../models/work-key-field-value';

@Component({
  selector: 'app-work-detail',
  imports: [RouterLink, FormsModule],
  templateUrl: './work-detail.html',
  styleUrl: './work-detail.css'
})
export class WorkDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly workService = inject(WorkService);
  private readonly keyFieldService = inject(WorkKeyFieldService);
  private readonly blockService = inject(RequiredBlockService);
  private readonly valueService = inject(WorkKeyFieldValueService);

  subjectId = 0;
  workId = 0;
  work: WorkItem | null = null;
  keyFields: WorkKeyFieldItem[] = [];
  blocks: RequiredBlockItem[] = [];
  matrix: KeyFieldValueMatrix | null = null;
  error: string | null = null;

  importText = '';
  importing = false;
  importResult: string | null = null;

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));
    this.workId = Number(this.route.snapshot.paramMap.get('workId'));

    this.workService.getById(this.workId).subscribe({
      next: (w) => {
        this.work = w;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load work';
      }
    });

    this.loadKeyFields();
    this.loadBlocks();
    this.loadMatrix();
  }

  loadKeyFields(): void {
    this.keyFieldService.getByWork(this.workId).subscribe({
      next: (items) => {
        this.keyFields = items;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load parameters';
      }
    });
  }

  loadBlocks(): void {
    this.blockService.getByWork(this.workId).subscribe({
      next: (items) => {
        this.blocks = items;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load artifacts';
      }
    });
  }

  loadMatrix(): void {
    this.valueService.getMatrix(this.workId).subscribe({
      next: (m) => {
        this.matrix = m;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to load assignments';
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
          this.error = `Import stopped (nothing imported): ${result.errors.join('; ')}`;
        } else {
          this.importResult = `Imported ${result.imported} value(s)`;
        }
        this.importText = '';
        this.loadMatrix();
      },
      error: (err) => {
        this.importing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Failed to import values';
      }
    });
  }

  getValue(student: MatrixStudent, keyFieldId: number): string {
    return student.values.find((v) => v.keyFieldId === keyFieldId)?.value ?? '';
  }

  removeKeyField(item: WorkKeyFieldItem): void {
    if (!confirm(`Delete parameter "${item.name}"?`)) {
      return;
    }

    this.keyFieldService.delete(item.id).subscribe({
      next: () => this.loadKeyFields(),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to delete parameter';
      }
    });
  }

  removeBlock(item: RequiredBlockItem): void {
    if (!confirm(`Delete artifact "${item.name}"?`)) {
      return;
    }

    this.blockService.delete(item.id).subscribe({
      next: () => this.loadBlocks(),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Failed to delete artifact';
      }
    });
  }
}
