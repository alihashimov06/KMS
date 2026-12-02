export interface Profile {
  id: string;
  userName: string;
  roles: string[];
}
export interface Page<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}
export interface Notice {
  id: string;
  message: string;
  createdAt: string;
  kind: string;
}
export interface Department {
  id: string;
  name: string;
}
export interface Dashboard {
  asOfDate: string;
  pendingDocumentCount: number;
  pendingDocuments: { id: string; title: string; version: number }[];
  scientificActivities: {
    total: number;
    article: number;
    conference: number;
    project: number;
    grant: number;
    methodicalGuide: number;
    book: number;
    teachingAid: number;
    methodicalInstruction: number;
  };
}
export const roles: Record<string, string> = {
  DepartmentHead: "Kafedra müdiri",
  DepartmentSecretary: "Kafedra katibi",
  Teacher: "Müəllim",
  SuperAdmin: "Sistem administratoru",
};
