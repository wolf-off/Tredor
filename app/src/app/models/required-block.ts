export type BlockType = 'text' | 'chart' | 'code';

export interface RequiredBlockItem {
  id: number;
  name: string;
  blockType: BlockType;
  language?: string | null;
  isRequired: boolean;
  isUnique: boolean;
  comment?: string | null;
}

export interface RequiredBlockUpsert {
  name: string;
  blockType: BlockType;
  language?: string | null;
  isRequired: boolean;
  isUnique: boolean;
  comment?: string | null;
}
