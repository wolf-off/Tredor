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

interface ImportPhoto {
  id: number;
  name: string;
  previewUrl: string;
  base64: string;
  recognizeBase64: string;
  lines: string[];
  note: string;
  recognizing: boolean;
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
  importPhotos: ImportPhoto[] = [];
  private nextPhotoId = 0;
  importing = false;
  recognizing = false;

  showPhotoModal = false;
  photoUrl = '';
  photoDayLabel = '';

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
    return `${parts[2]}.${parts[1]}`;
  }

  attendancePercentValue(studentId: number): number {
    if (this.days.length === 0) {
      return -1;
    }
    const present = this.days.filter((d) => this.isPresent(d.id, studentId)).length;
    return Math.round((present / this.days.length) * 100);
  }

  attendancePercent(studentId: number): string {
    const value = this.attendancePercentValue(studentId);
    return value < 0 ? '—' : `${value}%`;
  }

  percentClass(studentId: number): string {
    const value = this.attendancePercentValue(studentId);
    if (value < 0) {
      return '';
    }
    if (value === 0) {
      return 'percent-zero';
    }
    if (value < 40) {
      return 'percent-red';
    }
    if (value < 60) {
      return 'percent-orange';
    }
    if (value < 80) {
      return 'percent-yellow';
    }
    return 'percent-green';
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
      present: false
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
    this.importPhotos = [];
    this.nextPhotoId = 0;
    this.recognizing = false;
    this.error = null;
    this.success = null;
    this.showImport = true;
  }

  onPhotosSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (files.length === 0) {
      return;
    }

    this.error = null;
    void this.processPhotos(files);
  }

  private async processPhotos(files: File[]): Promise<void> {
    this.recognizing = true;
    for (const file of files) {
      const photo: ImportPhoto = {
        id: this.nextPhotoId++,
        name: file.name,
        previewUrl: '',
        base64: '',
        recognizeBase64: '',
        lines: [],
        note: '',
        recognizing: true
      };
      this.importPhotos.push(photo);
      this.refreshImportText();
      await this.loadAndRecognize(photo, file);
    }
    this.recognizing = false;
  }

  private loadAndRecognize(photo: ImportPhoto, file: File): Promise<void> {
    return new Promise((resolve) => {
      const reader = new FileReader();
      reader.onload = () => {
        const dataUrl = reader.result as string;
        photo.previewUrl = dataUrl;
        photo.base64 = dataUrl.includes(',') ? dataUrl.substring(dataUrl.indexOf(',') + 1) : dataUrl;

        this.compressToMaxBytes(file, 300 * 1024)
          .then((compressed) => {
            photo.recognizeBase64 = compressed;
            this.recognizePhoto(photo, resolve);
          })
          .catch(() => {
            photo.recognizeBase64 = photo.base64;
            this.recognizePhoto(photo, resolve);
          });
      };
      reader.onerror = () => {
        photo.recognizing = false;
        this.refreshImportText();
        resolve();
      };
      reader.readAsDataURL(file);
    });
  }

  private recognizePhoto(photo: ImportPhoto, done: () => void): void {
    this.service.recognize(this.subjectId, photo.recognizeBase64).subscribe({
      next: (result) => {
        photo.lines = result.lines ?? [];
        photo.note = `Распознано имён: ${photo.lines.length}`;
        photo.recognizing = false;
        this.refreshImportText();
        done();
      },
      error: (err) => {
        photo.lines = [];
        photo.note = '';
        photo.recognizing = false;
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось распознать фото';
        this.refreshImportText();
        done();
      }
    });
  }

  refreshImportText(): void {
    if (this.importPhotos.length > 0) {
      this.importText = this.importPhotos.flatMap((p) => p.lines).join('\n');
    }
  }

  removePhoto(id: number): void {
    this.importPhotos = this.importPhotos.filter((p) => p.id !== id);
    if (this.importPhotos.length > 0) {
      this.refreshImportText();
    } else {
      this.importText = '';
    }
  }

  private compressToMaxBytes(file: File, maxBytes: number): Promise<string> {
    return new Promise((resolve, reject) => {
      const url = URL.createObjectURL(file);
      const img = new Image();

      img.onload = () => {
        URL.revokeObjectURL(url);

        let quality = 0.9;
        let scale = 1;
        const maxBase64Length = Math.ceil((maxBytes * 4) / 3);

        const encode = (): string => {
          const w = Math.max(1, Math.round(img.width * scale));
          const h = Math.max(1, Math.round(img.height * scale));
          const canvas = document.createElement('canvas');
          canvas.width = w;
          canvas.height = h;
          const ctx = canvas.getContext('2d');
          if (!ctx) {
            throw new Error('Не удалось создать canvas');
          }
          ctx.drawImage(img, 0, 0, w, h);
          const dataUrl = canvas.toDataURL('image/jpeg', quality);
          return dataUrl.includes(',') ? dataUrl.substring(dataUrl.indexOf(',') + 1) : dataUrl;
        };

        try {
          let base64 = encode();

          while (base64.length > maxBase64Length && quality > 0.1) {
            quality -= 0.1;
            base64 = encode();
          }

          while (base64.length > maxBase64Length && scale > 0.1) {
            scale -= 0.1;
            quality = Math.min(quality, 0.7);
            base64 = encode();
          }

          resolve(base64);
        } catch (err) {
          reject(err);
        }
      };

      img.onerror = () => {
        URL.revokeObjectURL(url);
        reject(new Error('Не удалось загрузить изображение'));
      };

      img.src = url;
    });
  }

  openPhoto(day: AttendanceDay): void {
    this.photoUrl = `http://localhost:5180/api/subjects/${this.subjectId}/attendance/days/${day.id}/photo`;
    this.photoDayLabel = this.formatDay(day.day);
    this.showPhotoModal = true;
  }

  closePhoto(): void {
    this.showPhotoModal = false;
  }

  importAttendance(): void {
    if (!this.importText.trim()) {
      return;
    }

    this.importing = true;
    this.error = null;
    this.success = null;

    this.service.importAttendance(this.subjectId, this.importText, this.importDay || null, this.importPhotos[0]?.base64 ?? null).subscribe({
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
