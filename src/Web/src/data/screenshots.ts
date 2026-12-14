export interface Screenshot {
  title: string
  description: string
}

export const screenshots: Screenshot[] = [
  { title: 'TikTok login', description: 'Sign in through the in-app WebView. Session cookies remain on your device.' },
  { title: 'Friend list', description: 'Manage usernames, optional messages, and which chats are included.' },
  { title: 'Flexible scheduling', description: 'Choose an interval or a fixed daily time for scheduled runs.' },
  { title: 'Run history', description: 'Review per-run results and export activity logs.' },
  { title: 'Offline recovery', description: 'Network-aware scheduling retries when connectivity returns.' },
  { title: 'In-app updates', description: 'Check releases and verify APK checksums before installation.' }
]

export interface HowStep {
  number: number
  title: string
  description: string
}

export const howItWorks: HowStep[] = [
  {
    number: 1,
    title: 'Log in to TikTok',
    description: 'Sign in once inside the in-app WebView. Cookies stay on your device.'
  },
  {
    number: 2,
    title: 'Add your friends',
    description: 'Drop in usernames or group names. Toggle individuals on or off any time.'
  },
  {
    number: 3,
    title: 'Pick a schedule',
    description: 'Run every N hours, or at a fixed daily time. Configure retries and the battery rule.'
  },
  {
    number: 4,
    title: 'Streaks send themselves',
    description: 'A foreground service opens TikTok and sends each message. Follow progress from notifications.'
  }
]
