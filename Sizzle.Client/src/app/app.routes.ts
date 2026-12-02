import { Routes } from '@angular/router';
import { adminGuard } from './core/auth/admin.guard';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    data: { fullBleed: true },
    loadComponent: () => import('./features/feed/feed-page/feed-page').then((m) => m.FeedPage),
  },
  {
    path: 'explore',
    loadComponent: () => import('./features/recipes/explore/explore').then((m) => m.Explore),
  },
  {
    path: 'login',
    data: { fullBleed: true },
    loadComponent: () => import('./features/auth/login/login').then((m) => m.Login),
  },
  {
    path: 'register',
    data: { fullBleed: true },
    loadComponent: () => import('./features/auth/register/register').then((m) => m.Register),
  },
  {
    path: 'confirm-email/:userId',
    data: { fullBleed: true },
    loadComponent: () =>
      import('./features/auth/confirm-email/confirm-email').then((m) => m.ConfirmEmail),
  },
  {
    path: 'auth/google-callback',
    loadComponent: () =>
      import('./features/auth/google-callback/google-callback').then((m) => m.GoogleCallback),
  },
  {
    path: 'following',
    canActivate: [authGuard],
    loadComponent: () => import('./features/recipes/following/following').then((m) => m.Following),
  },
  {
    path: 'recipes/new',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/recipes/recipe-form/recipe-form').then((m) => m.RecipeForm),
  },
  {
    path: 'recipes/:id/edit',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/recipes/recipe-form/recipe-form').then((m) => m.RecipeForm),
  },
  {
    path: 'recipes/:id',
    loadComponent: () =>
      import('./features/recipes/recipe-detail/recipe-detail').then((m) => m.RecipeDetail),
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    loadComponent: () => import('./features/users/profile/profile').then((m) => m.Profile),
  },
  {
    path: 'premium',
    canActivate: [authGuard],
    loadComponent: () => import('./features/premium/premium').then((m) => m.Premium),
  },
  {
    path: 'payouts',
    canActivate: [authGuard],
    loadComponent: () => import('./features/payouts/payouts').then((m) => m.Payouts),
  },
  {
    path: 'support',
    canActivate: [authGuard],
    loadComponent: () => import('./features/support/support-page').then((m) => m.SupportPage),
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./features/admin/admin-layout/admin-layout').then((m) => m.AdminLayout),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'users' },
      {
        path: 'users',
        loadComponent: () => import('./features/admin/users/admin-users').then((m) => m.AdminUsers),
      },
      {
        path: 'tickets',
        data: { admin: true },
        loadComponent: () =>
          import('./features/support/tickets-workspace/tickets-workspace').then(
            (m) => m.TicketsWorkspace,
          ),
      },
      {
        path: 'recipes',
        loadComponent: () =>
          import('./features/admin/recipes/admin-recipes').then((m) => m.AdminRecipes),
      },
      {
        path: 'orders',
        loadComponent: () =>
          import('./features/admin/orders/admin-orders').then((m) => m.AdminOrders),
      },
      {
        path: 'payouts',
        loadComponent: () =>
          import('./features/admin/payouts/admin-payouts').then((m) => m.AdminPayouts),
      },
      {
        path: 'logs',
        loadComponent: () => import('./features/admin/logs/admin-logs').then((m) => m.AdminLogs),
      },
    ],
  },
  {
    path: 'users/:id',
    loadComponent: () => import('./features/users/user-page/user-page').then((m) => m.UserPage),
  },
  { path: '**', redirectTo: '' },
];
