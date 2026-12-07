import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { WorkService } from '../services/work.service';
import { WorkKeyFieldService } from '../services/work-key-field.service';
import { RequiredBlockService } from '../services/required-block.service';
import { WorkItem } from '../models/work';
import { WorkKeyFieldItem } from '../models/work-key-field';
import { RequiredBlockItem } from '../models/required-block';

@Component({
  selector: 'app-work-detail',
  imports: [RouterLink],
  templateUrl: './work-detail.html',
  styleUrl: './work-detail.css'
})
export class WorkDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly workService = inject(WorkService);
  private readonly keyFieldService = inject(WorkKeyFieldService);
  private readonly blockService = inject(RequiredBlockService);

  subjectId = 0;
  workId = 0;
  work: WorkItem | null = null;
  keyFields: WorkKeyFieldItem[] = [];
  blocks: RequiredBlockItem[] = [];
  error: string | null = null;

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
