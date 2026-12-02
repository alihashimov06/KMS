export const pages = [
  ["", "Ümumi baxış"],
  ["forma-2", "Forma 2"],
  ["forma-6", "Forma 6"],
  ["forma-3", "Forma 3"],
  ["bolgu", "İş yükü bölgüsü"],
  ["tarixce", "Bölgü tarixçəsi"],
] as const;
export type Row = {
  id: string;
  cells: string[];
  source: string;
  lecture: string | null;
};
export type Source = { id: string; name: string; size: number };
export type Assignment = {
  rowId: string;
  column: number;
  teacherId: string;
  hours: number;
};
export type State = {
  rows: Row[];
  six: Row[];
  file: Source | null;
  checked: boolean;
  converted: boolean;
  review: boolean;
  sixChecked: boolean;
  assignments: Assignment[];
  fund: number | null;
};
export type Revision = {
  version: number;
  operation: string;
  actor: string;
  at: string;
  hours: number;
  assignedHours: number;
  review: boolean;
};
export type WorkspaceData = {
  version: number;
  state: State;
  history: Revision[];
};
export type Teacher = {
  id: string;
  firstName: string;
  lastName: string;
  position: string;
  academicDegree?: string;
  academicTitle?: string;
};
export type Commit = (action: string, body?: object) => Promise<boolean>;
export const labels2 = [
  "Qrup",
  "Tədris dili",
  "Tələbələrin sayı",
  "Fənnin adı",
  "Cəmi",
  "Mühazirə",
  "Məşğələ",
  "Laboratoriya",
  "Kurs işi / kurs layihəsi",
  "Diplom layihəsi",
  "Həftələrin sayı",
  "Başlanğıc tarixi",
  "Bitmə tarixi",
  "Sessiyanın başlanğıcı",
  "Sessiyanın sonu",
  "Həftəlik saat sayı",
  "Məsləhət saatları",
  "İmtahan saatları",
  "İmtahan suallarının hazırlanması",
  "Kursun tamamlanma vəziyyəti",
];
export const labels6 = [
  "Sıra",
  "Fənnin adı",
  "Qrupun nömrəsi",
  "Tələbələrin sayı",
  "Birləşmələrin işarəsi",
  "Mühazirə",
  "Plan üzrə",
  "Yarımqrupların sayı",
  "Cəmi",
  "Plan üzrə",
  "Yarımqrupların sayı",
  "Cəmi",
  "Seminar",
  "Kurs işi",
  "Kurs layihəsi",
  "Təcrübəyə rəhbərlik",
  "Buraxılış işinə rəhbərlik",
  "Buraxılış işinə rəy",
  "Magistr dissertasiyasına rəhbərlik",
  "Magistr dissertasiyasına məsləhət",
  "Magistr proqramına rəhbərlik",
  "Referat",
  "Məqbul",
  "Məsləhət",
  "İmtahan",
  "DAK",
  "Kafedraya rəhbərlik",
  "Doktorantura",
  "Magistr dissertasiyasına rəy",
  "Digər dərs yükü",
  "Cəmi",
];
export const distributableColumns = [5, 8, 11, 13, 14, 22, 23, 24];
export const distributableHours = (rows: Row[]) =>
  rows.reduce(
    (sum, row) =>
      sum + distributableColumns.reduce((n, i) => n + num(row.cells[i]), 0),
    0,
  );
export const kind = (c: number) =>
  c === 8 ? "Məşğələ" : c === 11 ? "Laboratoriya" : labels6[c];
export const group2 = (i: number) =>
  i < 4
    ? "Əsas məlumatlar"
    : i < 10
      ? "Tədris planı üzrə saatlar"
      : i < 13
        ? "Semestr müddətində"
        : i < 15
          ? "Sessiya"
          : "Əlavə məlumatlar";
export const group6 = (i: number) =>
  i < 5
    ? "Əsas məlumatlar"
    : i === 5
      ? "Mühazirə"
      : i < 9
        ? "Məşğələ"
        : i < 12
          ? "Laboratoriya"
          : i < 30
            ? "Digər yük kateqoriyaları"
            : "Yekun";
export const actions: Record<string, string> = {
  edit: "Forma 2 redaktə edildi",
  import: "Sənəd idxal edildi",
  validate2: "Forma 2 yoxlanıldı",
  convert: "Forma 6 yaradıldı",
  edit6: "Forma 6 redaktə edildi",
  validate6: "Forma 6 yoxlanıldı",
  trial: "Sınaq bölgüsü saxlanıldı",
  restore: "Versiya bərpa edildi",
};
export const fmt = (value: number) =>
  value.toLocaleString("az-AZ", { maximumFractionDigits: 2 });
export const date = (value: string) =>
  new Date(value).toLocaleString("az-AZ", {
    dateStyle: "short",
    timeStyle: "short",
  });
export const num = (value: string) => Number(value?.replace(",", ".")) || 0;
export const total = (rows: Row[]) =>
  rows.reduce((n, r) => n + num(r.cells[30]), 0);
export const blank = (): Row => ({
  id: crypto.randomUUID(),
  cells: Array(20).fill(""),
  source: "Əl ilə daxil edilib",
  lecture: null,
});
export const missing3 = "Rəsmi Forma 3 şablonu hələ təqdim edilməyib.";
export function download(blob: Blob, name: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = name;
  a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
