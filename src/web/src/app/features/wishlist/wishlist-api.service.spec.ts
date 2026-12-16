import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import type { UpdateEditionRequest, WishlistEntry } from '../../core/api/models';
import { WishlistApiService } from './wishlist-api.service';

describe('WishlistApiService', () => {
  let service: WishlistApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(WishlistApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  describe('saveEdition', () => {
    const payload: UpdateEditionRequest = {
      isbn13: null,
      publisher: 'Crown',
      language: 'en',
      translator: null,
      publicationYear: null,
      pageCount: null,
      coverType: 'Unknown',
      narrator: null,
      durationMinutes: null,
    };

    it('puts the edition details to the wish-scoped endpoint in a single request', () => {
      let saved: WishlistEntry | undefined;
      service.saveEdition('wish-1', payload).subscribe((entry) => (saved = entry));

      const request = httpMock.expectOne('/api/v1/wishlist/wish-1/edition');
      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual(payload);

      request.flush({ id: 'wish-1', language: 'en' });
      expect(saved?.id).toBe('wish-1');
    });

    it('surfaces an already-owned conflict to the caller', () => {
      let status: number | undefined;
      service.saveEdition('wish-1', payload).subscribe({ error: (error) => (status = error.status) });

      httpMock
        .expectOne('/api/v1/wishlist/wish-1/edition')
        .flush({ errorCode: 'wishlist_entry.already_owned' }, { status: 409, statusText: 'Conflict' });

      expect(status).toBe(409);
    });
  });
});
