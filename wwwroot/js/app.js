const ALL_ROLES = ['inspector', 'lead', 'admin'];

const NAV = [
  { href: '/dashboard.html', label: 'Dashboard', roles: ALL_ROLES },
  { href: '/inspections.html', label: 'Inspections', roles: ALL_ROLES },
  { href: '/sites.html', label: 'Sites', roles: ALL_ROLES },
  { href: '/certificates.html', label: 'Certificates', roles: ALL_ROLES },
  { href: '/reports.html', label: 'Reports', roles: ['lead', 'admin'] },
  { href: '/team.html', label: 'Team', roles: ['admin'] },
  { href: '/admin.html', label: 'Administration', roles: ['admin'] },
  { href: '/profile.html', label: 'Profile', roles: ALL_ROLES }
];

async function api(path, options = {}) {
  const res = await fetch(path, {
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    ...options
  });
  if (res.status === 401 && !path.startsWith('/auth/')) {
    location.href = '/login.html';
    throw new Error('Your session has ended.');
  }
  const type = res.headers.get('content-type') || '';
  const body = type.includes('application/json') ? await res.json() : await res.text();
  if (!res.ok) {
    const message = body && body.error ? body.error : res.status === 403 ? 'You do not have access to this action.' : `Request failed (${res.status}).`;
    throw new Error(message);
  }
  return body;
}

function esc(value) {
  return String(value ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

function badge(value) {
  const text = String(value || '').replace('_', ' ');
  return value ? `<span class="badge ${esc(value)}">${esc(text)}</span>` : '';
}

function fmtDate(value) {
  if (!value) return '';
  return new Date(value).toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
}

function toast(message, isError = false) {
  let el = document.getElementById('toast');
  if (!el) {
    el = document.createElement('div');
    el.id = 'toast';
    document.body.appendChild(el);
  }
  el.textContent = message;
  el.className = isError ? 'error' : '';
  el.style.display = 'block';
  clearTimeout(el._timer);
  el._timer = setTimeout(() => { el.style.display = 'none'; }, 4000);
}

function hasRole(me, ...roles) {
  return roles.includes(me.role);
}

async function boot(allowedRoles = ALL_ROLES) {
  const me = await api('/api/me');
  if (!allowedRoles.includes(me.role)) {
    location.href = '/dashboard.html';
    throw new Error('Not available for this role.');
  }
  const links = NAV.filter(n => n.roles.includes(me.role))
    .map(n => `<a href="${n.href}" class="${location.pathname === n.href ? 'active' : ''}">${n.label}</a>`)
    .join('');
  document.getElementById('app-header').innerHTML = `
    <header class="topbar">
      <div class="brand">FieldSafe Inspections</div>
      <nav>${links}</nav>
      <div class="who">${esc(me.name)} &middot; ${esc(me.role)} &middot; ${esc(me.region)}
        <button class="secondary" id="logout">Sign out</button></div>
    </header>`;
  document.getElementById('logout').addEventListener('click', async () => {
    await api('/auth/logout', { method: 'POST' });
    location.href = '/login.html';
  });
  return me;
}
