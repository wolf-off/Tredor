import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { SubjectService } from '../services/subject.service';
import { AttendanceService } from '../services/attendance.service';
import { SubjectItem } from '../models/subject';
import { AttendanceDay, AttendanceStudent, SaveAttendanceDay } from '../models/attendance';

interface ModalRow {
  studentId: number;
  fullName: string | null;
  email: string | null;
  present: boolean;
}

@Component({
  selector: 'app-attendance',
  imports: [RouterLink, FormsModule],
  templateUrl: './attendance.html',
  styleUrl: './attendance.css'
})
export class Attendance implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly subjectService = inject(SubjectService);
  private readonly service = inject(AttendanceService);

  subjectId = 0;
  subject: SubjectItem | null = null;
  days: AttendanceDay[] = [];
  students: AttendanceStudent[] = [];
  private recordMap = new Map<string, boolean>();

  loading = true;
  error: string | null = null;
  success: string | null = null;

  showDayModal = false;
  editingDayId: number | null = null;
  modalDay = '';
  modalRows: ModalRow[] = [];
  saving = false;

  showImport = false;
  importText = '';
  importDay = '';
  importing = false;

  ngOnInit(): void {
    this.subjectId = Number(this.route.snapshot.paramMap.get('id'));

    this.subjectService.getById(this.subjectId).subscribe({
      next: (s) => {
        this.subject = s;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить предмет';
      }
    });

    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;

    this.service.getTable(this.subjectId).subscribe({
      next: (table) => {
        this.days = table.days;
        this.students = table.students;
        this.recordMap = new Map(
          table.records.map((r) => [`${r.dayId}:${r.studentId}`, r.present])
        );
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить посещаемость';
        this.loading = false;
      }
    });
  }

  private recordKey(dayId: number, studentId: number): string {
    return `${dayId}:${studentId}`;
  }

  isPresent(dayId: number, studentId: number): boolean {
    return this.recordMap.get(this.recordKey(dayId, studentId)) ?? false;
  }

  displayName(s: AttendanceStudent): string {
    return s.fullName ?? s.email ?? `#${s.studentId}`;
  }

  formatDay(day: string): string {
    const parts = day.split('-');
    if (parts.length !== 3) {
      return day;
    }
    return `${parts[2]}.${parts[1]}.${parts[0]}`;
  }

  private today(): string {
    const now = new Date();
    const m = String(now.getMonth() + 1).padStart(2, '0');
    const d = String(now.getDate()).padStart(2, '0');
    return `${now.getFullYear()}-${m}-${d}`;
  }

  openAddDay(): void {
    this.editingDayId = null;
    this.modalDay = this.today();
    this.modalRows = this.students.map((s) => ({
      studentId: s.studentId,
      fullName: s.fullName,
      email: s.email,
      present: true
    }));
    this.showDayModal = true;
  }

  openEditDay(day: AttendanceDay): void {
    this.editingDayId = day.id;
    this.modalDay = day.day;
    this.modalRows = this.students.map((s) => ({
      studentId: s.studentId,
      fullName: s.fullName,
      email: s.email,
      present: this.isPresent(day.id, s.studentId)
    }));
    this.showDayModal = true;
  }

  closeDayModal(): void {
    this.showDayModal = false;
  }

  saveDay(): void {
    if (!this.modalDay) {
      return;
    }

    this.saving = true;
    this.error = null;
    this.success = null;

    const payload: SaveAttendanceDay = {
      day: this.modalDay,
      records: this.modalRows.map((r) => ({ studentId: r.studentId, present: r.present }))
    };

    const done = () => {
      this.saving = false;
      this.showDayModal = false;
      this.success = this.editingDayId ? 'День обновлён.' : 'День добавлен.';
      this.load();
    };

    const fail = (err: any) => {
      this.saving = false;
      this.error = err?.error?.message ?? err?.message ?? 'Не удалось сохранить день';
    };

    if (this.editingDayId == null) {
      this.service.addDay(this.subjectId, payload).subscribe({ next: done, error: fail });
    } else {
      this.service.updateDay(this.subjectId, this.editingDayId, payload).subscribe({ next: done, error: fail });
    }
  }

  deleteDay(day: AttendanceDay): void {
    if (!confirm(`Удалить день "${this.formatDay(day.day)}"?`)) {
      return;
    }

    this.service.deleteDay(this.subjectId, day.id).subscribe({
      next: () => {
        this.success = 'День удалён.';
        this.load();
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось удалить день';
      }
    });
  }

  openImport(): void {
    this.importDay = this.today();
    this.importText = '';
    this.error = null;
    this.success = null;
    this.showImport = true;
  }

  importAttendance(): void {
    if (!this.importText.trim()) {
      return;
    }

    this.importing = true;
    this.error = null;
    this.success = null;

    this.service.importAttendance(this.subjectId, this.importText, this.importDay || null).subscribe({
      next: (result) => {
        this.importing = false;
        if (result.errors.length) {
          this.error = 'Импорт не выполнен: ' + result.errors.join('; ');
        } else {
          this.success = `Импортирован день ${this.formatDay(result.day)}: присутствовало ${result.present}, отсутствовало ${result.absent}`;
          this.importText = '';
          this.showImport = false;
        }
        this.load();
      },
      error: (err) => {
        this.importing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось импортировать посещаемость';
      }
    });
  }
}
