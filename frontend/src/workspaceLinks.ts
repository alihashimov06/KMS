import { Bell, BookOpen, CalendarDays, FileBarChart, Files, LayoutDashboard, NotebookPen, UsersRound, Layers3 } from "lucide-react";

export function workspaceLinks(roles: string[]) {
  const head = roles.includes("DepartmentHead");
  const teacher = roles.includes("Teacher");
  const secretary = roles.includes("DepartmentSecretary");
  return [
    { to: "/", label: "İş paneli", icon: LayoutDashboard, show: true },
    { to: "/staff", label: "Əməkdaşlar", icon: UsersRound, show: head },
    { to: "/scientific-activities", label: "Elmi fəaliyyət", icon: BookOpen, show: head || teacher },
    { to: "/work-plans", label: "Fərdi iş planları", icon: NotebookPen, show: head || teacher },
    { to: "/workload", label: "İş yükünün bölüşdürülməsi", icon: Layers3, show: head },
    { to: "/meetings", label: "Kafedra iclasları", icon: CalendarDays, show: head || teacher || secretary },
    { to: "/documents", label: "Sənədlər", icon: Files, show: head || secretary || teacher },
    { to: "/reports", label: "Hesabatlar", icon: FileBarChart, show: head },
    { to: "/notifications", label: "Bildirişlər", icon: Bell, show: true },
  ].filter(link => link.show);
}
