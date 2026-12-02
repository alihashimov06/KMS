import { useQuery } from "@tanstack/react-query";
import { Department, Page } from "./models";
import { api } from "./session";

export function useDepartments() {
  return useQuery({
    queryKey: ["departments"],
    queryFn: () => api<Page<Department>>("departments"),
  });
}
