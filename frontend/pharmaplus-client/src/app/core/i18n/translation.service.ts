import { Injectable, computed, effect, signal } from '@angular/core';
import { SupportedLanguage, TRANSLATIONS } from './translations';

const STORAGE_KEY = 'pharmaplus_lang';

@Injectable({ providedIn: 'root' })
export class TranslationService {
  private readonly _lang = signal<SupportedLanguage>(this.loadInitialLanguage());

  readonly lang = this._lang.asReadonly();
  readonly dir = computed<'rtl' | 'ltr'>(() => (this._lang() === 'ar' ? 'rtl' : 'ltr'));
  readonly isRtl = computed(() => this._lang() === 'ar');

  constructor() {
    effect(() => {
      const currentLang = this._lang();
      const currentDir = this.dir();
      document.documentElement.lang = currentLang;
      document.documentElement.dir = currentDir;
      localStorage.setItem(STORAGE_KEY, currentLang);
    });
  }

  toggleLanguage(): void {
    this._lang.update(lang => (lang === 'ar' ? 'en' : 'ar'));
  }

  setLanguage(lang: SupportedLanguage): void {
    this._lang.set(lang);
  }

  t(key: string): string {
    const dict = TRANSLATIONS[this._lang()];
    return dict[key] ?? key;
  }

  private loadInitialLanguage(): SupportedLanguage {
    const saved = localStorage.getItem(STORAGE_KEY);
    return saved === 'en' || saved === 'ar' ? saved : 'ar';
  }
}

