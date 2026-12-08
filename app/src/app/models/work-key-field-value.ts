export interface MatrixValue {
  keyFieldId: number;
  value?: string | null;
}

export interface MatrixStudent {
  studentId: number;
  fullName: string | null;
  email: string | null;
  values: MatrixValue[];
}

export interface KeyFieldValueMatrix {
  workId: number;
  keyFieldIds: number[];
  keyFieldNames: string[];
  students: MatrixStudent[];
}

export interface KeyFieldValueDto {
  keyFieldId: number;
  keyFieldName: string;
  value?: string | null;
}

export interface StudentKeyFieldValues {
  studentId: number;
  fullName: string | null;
  email: string | null;
  values: KeyFieldValueDto[];
}

export interface KeyFieldValueInput {
  keyFieldId: number;
  value?: string | null;
}
