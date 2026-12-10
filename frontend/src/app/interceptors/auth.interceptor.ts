
import { HttpInterceptorFn } from '@angular/common/http';

const API_URL = 'http://localhost:5229/api';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = localStorage.getItem('auth_token');

  if (!token || !req.url.startsWith(API_URL)) {
    return next(req);
  }

  const authReq = req.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`
    }
  });

  return next(authReq);
};
