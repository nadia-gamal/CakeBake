export interface Profile {
  fullName: string;
  email: string;
  currentImage: string | null;
}

export interface UpdateProfileResponse {
  message: string;
}
