// Stable filter codes are shared by the API and navigation URL.
export enum Filter {
  All = 1,
  Unassigned = 2,
  Assigned = 3,
  Mine = 4,
  Review = 5,
  Evidence = 6,
  Overdue = 7,
  Approval = 8,
  Completed = 9,
}
export const filters = [
  { label: 'All cases', value: Filter.All },
  { label: 'Unassigned', value: Filter.Unassigned },
  { label: 'Assigned', value: Filter.Assigned },
  { label: 'Assigned to me', value: Filter.Mine },
  { label: 'Manual review', value: Filter.Review },
  { label: 'Outstanding evidence', value: Filter.Evidence },
  { label: 'Overdue evidence', value: Filter.Overdue },
  { label: 'Awaiting approval', value: Filter.Approval },
  { label: 'Completed', value: Filter.Completed },
]
