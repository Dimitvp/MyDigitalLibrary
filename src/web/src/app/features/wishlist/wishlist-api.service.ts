import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, of, switchMap } from 'rxjs';
import { CatalogApiService } from '../../core/api/catalog-api.service';
import type {
  CreateWishlistEntryRequest,
  FindCoverResult,
  FulfillWishlistEntryRequest,
  LibraryItem,
  UpdateEditionRequest,
  UpdateWishlistEntryRequest,
  WishlistEntry,
} from '../../core/api/models';

@Injectable({ providedIn: 'root' })
export class WishlistApiService {
  private readonly http = inject(HttpClient);
  private readonly catalog = inject(CatalogApiService);
  private readonly baseUrl = '/api/v1/wishlist';

  list(): Observable<WishlistEntry[]> {
    return this.http.get<WishlistEntry[]>(this.baseUrl);
  }

  create(request: CreateWishlistEntryRequest): Observable<WishlistEntry> {
    return this.http.post<WishlistEntry>(this.baseUrl, request);
  }

  update(id: string, request: UpdateWishlistEntryRequest): Observable<WishlistEntry> {
    return this.http.put<WishlistEntry>(`${this.baseUrl}/${id}`, request);
  }

  /**
   * Saves the wish's edition details in one request: the server re-runs the
   * already-owned check and creates and links an edition for a bare wish.
   */
  saveEdition(id: string, request: UpdateEditionRequest): Observable<WishlistEntry> {
    return this.http.put<WishlistEntry>(`${this.baseUrl}/${id}/edition`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  fulfill(id: string, request: FulfillWishlistEntryRequest): Observable<LibraryItem> {
    return this.http.post<LibraryItem>(`${this.baseUrl}/${id}/fulfill`, request);
  }

  findCover(id: string): Observable<FindCoverResult> {
    return this.http.post<FindCoverResult>(`${this.baseUrl}/${id}/find-cover`, {});
  }

  /** Points the entry at an edition, keeping every other wish field as it is. */
  linkEdition(entry: WishlistEntry, editionId: string): Observable<WishlistEntry> {
    return this.update(entry.id, {
      desiredFormat: entry.desiredFormat,
      priority: entry.priority,
      preferredEditionId: editionId,
      maxPrice: entry.maxPrice,
      note: entry.note,
      isOutOfStock: entry.isOutOfStock,
    });
  }

  // Wishlist entries only get an edition once the user attaches a cover or
  // fills in edition details — until then preferredEditionId is null, so
  // anything edition-level (like a cover upload) needs to lazily create one.
  ensureEditionId(entry: WishlistEntry): Observable<string> {
    if (entry.preferredEditionId) return of(entry.preferredEditionId);

    return this.catalog
      .createEdition(entry.workId, {
        format: entry.desiredFormat,
        isbn13: null,
        publisher: null,
        language: null,
        translator: null,
        publicationYear: null,
        pageCount: null,
        coverType: null,
        narrator: null,
        durationMinutes: null,
        coverUrl: null,
      })
      .pipe(switchMap((created) => this.linkEdition(entry, created.id).pipe(map(() => created.id))));
  }

  /** Uploads a cover for the entry, creating its edition first if it has none yet. */
  uploadCover(entry: WishlistEntry, file: File): Observable<{ coverImageUrl: string }> {
    return this.ensureEditionId(entry).pipe(switchMap((editionId) => this.catalog.uploadCover(editionId, file)));
  }
}
