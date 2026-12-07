import { Routes } from '@angular/router';
import { SubjectList } from './subjects/subject-list';
import { SubjectForm } from './subjects/subject-form';

export const routes: Routes = [
  { path: '', redirectTo: 'subjects', pathMatch: 'full' },
  { path: 'subjects', component: SubjectList },
  { path: 'subjects/new', component: SubjectForm },
  { path: 'subjects/:id/edit', component: SubjectForm }
];
