export type TripRole = 'Owner' | 'Editor' | 'Viewer'
export type MemberRole = Exclude<TripRole, 'Owner'>
export const MEMBER_ROLES: MemberRole[] = ['Editor', 'Viewer']

export interface TripAccessInfo {
  role: TripRole
}

export interface TripMember {
  userId: string
  name: string
  email: string
  role: TripRole
  isYou: boolean
}

export interface TripInvite {
  token: string
  role: MemberRole
}

export interface InvitePreview {
  tripId: string
  tripName: string
  startDate: string
  endDate: string
  role: MemberRole
}

export interface AcceptedInvite {
  tripId: string
  role: MemberRole
}
