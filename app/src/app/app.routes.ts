import { Routes } from '@angular/router';
import { SubjectList } from './subjects/subject-list';
import { SubjectForm } from './subjects/subject-form';
import { SubjectDetail } from './subjects/subject-detail';
import { SubjectStudents } from './subjects/subject-students';
import { StudentForm } from './subjects/student-form';
import { WorkForm } from './subjects/work-form';
import { WorkDetail } from './subjects/work-detail';
import { KeyFieldForm } from './subjects/key-field-form';
import { BlockForm } from './subjects/block-form';

export const routes: Routes = [
  { path: '', redirectTo: 'subjects', pathMatch: 'full' },
  { path: 'subjects', component: SubjectList },
  { path: 'subjects/new', component: SubjectForm },
  { path: 'subjects/:id', component: SubjectDetail },
  { path: 'subjects/:id/edit', component: SubjectForm },
  { path: 'subjects/:id/students', component: SubjectStudents },
  { path: 'subjects/:id/students/new', component: StudentForm },
  { path: 'subjects/:id/students/:studentId/edit', component: StudentForm },
  { path: 'subjects/:id/works/new', component: WorkForm },
  { path: 'subjects/:id/works/:workId/edit', component: WorkForm },
  { path: 'subjects/:id/works/:workId', component: WorkDetail },
  { path: 'subjects/:id/works/:workId/key-fields/new', component: KeyFieldForm },
  { path: 'subjects/:id/works/:workId/key-fields/:keyFieldId/edit', component: KeyFieldForm },
  { path: 'subjects/:id/works/:workId/blocks/new', component: BlockForm },
  { path: 'subjects/:id/works/:workId/blocks/:blockId/edit', component: BlockForm }
];
