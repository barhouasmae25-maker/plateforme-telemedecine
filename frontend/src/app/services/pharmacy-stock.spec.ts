import { TestBed } from '@angular/core/testing';

import { PharmacyStock } from './pharmacy-stock';

describe('PharmacyStock', () => {
  let service: PharmacyStock;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(PharmacyStock);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
