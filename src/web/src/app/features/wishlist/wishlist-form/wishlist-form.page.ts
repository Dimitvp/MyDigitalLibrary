import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import type { BookFormat, CoverType, CreateWishlistEntryRequest, WishlistEntry } from '../../../core/api/models';
import { GenrePickerComponent } from '../../../shared/ui/genre-picker/genre-picker.component';
import { WishlistApiService } from '../wishlist-api.service';

interface WishlistFormControls {
  workTitle: FormControl<string>;
  authorNames: FormControl<string>;
  isbn13: FormControl<string>;
  language: FormControl<string>;
  publisher: FormControl<string>;
  pageCount: FormControl<number | null>;
  coverType: FormControl<CoverType>;
  desiredFormat: FormControl<BookFormat>;
  priority: FormControl<number>;
  note: FormControl<string>;
}

@Component({
  selector: 'app-wishlist-form-page',
  imports: [ReactiveFormsModule, TranslocoPipe, GenrePickerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './wishlist-form.page.html',
  styleUrl: './wishlist-form.page.scss',
})
export class WishlistFormPage {
  private readonly api = inject(WishlistApiService);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly formats: readonly BookFormat[] = ['Physical', 'Ebook', 'Audiobook'];
  protected readonly priorities = [1, 2, 3, 4, 5];
  protected readonly coverTypes: readonly CoverType[] = ['Unknown', 'Hardcover', 'Paperback'];

  protected readonly submitting = signal(false);
  protected readonly selectedGenres = signal<readonly string[]>([]);
  protected readonly coverFile = signal<File | null>(null);
  protected readonly coverPreviewUrl = signal<string | null>(null);

  protected readonly form = new FormGroup<WishlistFormControls>({
    workTitle: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    authorNames: new FormControl('', { nonNullable: true }),
    isbn13: new FormControl('', { nonNullable: true }),
    language: new FormControl('', { nonNullable: true }),
    publisher: new FormControl('', { nonNullable: true }),
    pageCount: new FormControl<number | null>(null, { validators: [Validators.min(1)] }),
    coverType: new FormControl<CoverType>('Unknown', { nonNullable: true }),
    desiredFormat: new FormControl<BookFormat>('Physical', { nonNullable: true }),
    priority: new FormControl(3, { nonNullable: true, validators: [Validators.required] }),
    note: new FormControl('', { nonNullable: true }),
  });

  // Drives which edition fields apply: page count is meaningless for an
  // audiobook, cover type only for a physical copy.
  protected readonly desiredFormat = toSignal(this.form.controls.desiredFormat.valueChanges, {
    initialValue: this.form.controls.desiredFormat.value,
  });

  constructor() {
    this.destroyRef.onDestroy(() => this.revokeCoverPreview());
  }

  protected priorityLabel(priority: number): string {
    return this.transloco.translate(`wishlist.priorityLevel.${priority}`);
  }

  protected onCoverSelected(input: HTMLInputElement): void {
    const file = input.files?.[0] ?? null;
    this.revokeCoverPreview();
    this.coverFile.set(file);
    this.coverPreviewUrl.set(file ? URL.createObjectURL(file) : null);
  }

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    const raw = this.form.getRawValue();
    const isAudiobook = raw.desiredFormat === 'Audiobook';
    const isPhysical = raw.desiredFormat === 'Physical';
    const genreNames = this.selectedGenres();

    const request: CreateWishlistEntryRequest = {
      workId: null,
      work: {
        title: raw.workTitle,
        originalTitle: null,
        description: null,
        firstPublicationYear: null,
        authorNames: raw.authorNames
          .split(',')
          .map((name) => name.trim())
          .filter((name) => name.length > 0),
        seriesName: null,
        seriesPosition: null,
        genreNames: genreNames.length > 0 ? [...genreNames] : null,
      },
      desiredFormat: raw.desiredFormat,
      priority: raw.priority,
      preferredEditionId: null,
      maxPrice: null,
      note: raw.note || null,
      isOutOfStock: false,
      isbn13: raw.isbn13 || null,
      language: raw.language || null,
      publisher: raw.publisher.trim() || null,
      pageCount: isAudiobook ? null : raw.pageCount,
      coverType: isPhysical && raw.coverType !== 'Unknown' ? raw.coverType : null,
    };

    this.api
      .create(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (entry) => this.uploadCoverThenLeave(entry),
        error: () => this.submitting.set(false),
      });
  }

  // The entry already exists by now, so a failed cover upload must not leave
  // the user on this form (re-submitting would create a duplicate) — send them
  // to the entry's edit page instead, where the cover can be retried.
  private uploadCoverThenLeave(entry: WishlistEntry): void {
    const coverFile = this.coverFile();
    if (!coverFile) {
      this.router.navigateByUrl('/wishlist');
      return;
    }

    this.api
      .uploadCover(entry, coverFile)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.router.navigateByUrl('/wishlist'),
        error: () => this.router.navigateByUrl(`/wishlist/${entry.id}/edit`),
      });
  }

  private revokeCoverPreview(): void {
    const url = this.coverPreviewUrl();
    if (url) URL.revokeObjectURL(url);
  }
}
