<script>
  import { currentUser, setAuthUser, clearAuthUser } from './lib/stores/auth.js';
  import { api } from './lib/api/client.js';

  let activeTab = 'auth'; // auth | availabilities | swaps | orders | admin
  let errorBanner = '';
  let successBanner = '';

  // Auth form states
  let loginUsername = '';
  let loginPassword = '';
  let regUsername = '';
  let regPassword = '';
  let regFullName = '';
  let regEmail = '';
  let regPhone = '';

  // Availabilities state
  let availabilities = [];
  let availDate = new Date(Date.now() + 86400000).toISOString().slice(0, 10);
  let canWorkMorning = true;
  let canWorkEvening = false;
  let availNotes = '';

  // Shift Swaps state
  let myAssignments = [];
  let coworkers = [];
  let pendingSwaps = [];
  let selectedAssignmentId = '';
  let selectedTargetUserId = '';
  let swapReason = '';

  // Supply Orders state
  let supplyOrders = [];
  let orderItemsSummary = '';
  let orderNotes = '';

  // Admin Panel state
  let adminStats = null;
  let adminUsers = [];

  function clearAlerts() {
    errorBanner = '';
    successBanner = '';
  }

  function navigate(tab) {
    clearAlerts();
    activeTab = tab;
    if (tab === 'availabilities') loadAvailabilities();
    if (tab === 'swaps') loadSwaps();
    if (tab === 'orders') loadSupplyOrders();
    if (tab === 'admin') loadAdminPanel();
  }

  async function handleLogin() {
    clearAlerts();
    try {
      const user = await api.login(loginUsername, loginPassword);
      setAuthUser(user);
      loginPassword = '';
      successBanner = `ברוך הבא, ${user.fullName} (${user.roleName})!`;
      navigate('availabilities');
    } catch (err) {
      errorBanner = err.message;
    }
  }

  function enterGuestMode() {
    clearAuthUser();
    clearAlerts();
    successBanner = 'נכנסת במצב אורח (ללא Token). פעולות מוגנות יחזירו 401 Unauthorized מהשרת.';
    activeTab = 'availabilities';
    loadAvailabilities();
  }

  async function handleRegister() {
    clearAlerts();
    try {
      const msg = await api.register({
        username: regUsername,
        password: regPassword,
        fullName: regFullName,
        email: regEmail,
        phoneNumber: regPhone
      });
      successBanner = typeof msg === 'string' && msg ? msg : 'נרשמת בהצלחה כעובד (Worker)!';
      regUsername = '';
      regPassword = '';
      regFullName = '';
      regEmail = '';
      regPhone = '';
    } catch (err) {
      errorBanner = err.message;
    }
  }

  function handleLogout() {
    clearAuthUser();
    clearAlerts();
    availabilities = [];
    myAssignments = [];
    pendingSwaps = [];
    supplyOrders = [];
    adminStats = null;
    adminUsers = [];
    activeTab = 'auth';
  }

  async function loadAvailabilities() {
    try {
      availabilities = await api.getAvailabilities();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function handleSubmitAvailability() {
    clearAlerts();
    const user = $currentUser;
    if (!user || !user.token) {
      errorBanner = '401 Unauthorized: אורח אינו מחובר עם אסימון (Token). יש להתחבר תחילה.';
      return;
    }
    try {
      await api.submitAvailability({
        userId: user.userId,
        targetDate: availDate,
        canWorkMorning,
        canWorkEvening,
        notes: availNotes
      });
      availNotes = '';
      successBanner = 'אילוץ הזמינות נשמר בהצלחה במסד הנתונים!';
      await loadAvailabilities();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function loadSwaps() {
    errorBanner = '';
    try {
      const [assigns, workers] = await Promise.all([
        api.getMyAssignments(),
        api.getCoworkers()
      ]);
      myAssignments = assigns;
      coworkers = workers;
      if (!selectedAssignmentId && myAssignments.length > 0) {
        selectedAssignmentId = String(myAssignments[0].assignmentId);
      }
      if (!selectedTargetUserId && coworkers.length > 0) {
        selectedTargetUserId = String(coworkers[0].userId);
      }
    } catch (err) {
      errorBanner = err.message;
      return;
    }

    // Manager-only endpoint: triggers 403 Forbidden for Worker so it can be demonstrated on screen
    try {
      pendingSwaps = await api.getPendingSwaps();
    } catch (err) {
      pendingSwaps = [];
      errorBanner = err.message;
    }
  }

  async function handleCreateSwap() {
    clearAlerts();
    try {
      await api.createShiftSwap({
        assignmentId: Number(selectedAssignmentId),
        requesterUserId: $currentUser?.userId ?? 0,
        targetUserId: Number(selectedTargetUserId),
        reason: swapReason
      });
      swapReason = '';
      successBanner = 'בקשת החלפת המשמרת נשלחה בהצלחה וממתינה לאישור מנהל!';
      await loadSwaps();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function handleReviewSwap(swapId, isApproved) {
    clearAlerts();
    try {
      await api.reviewShiftSwap({
        swapId,
        isApproved,
        reviewerUserId: $currentUser?.userId ?? 0
      });
      successBanner = isApproved ? 'בקשת ההחלפה אושרה והשיבוץ עודכן!' : 'בקשת ההחלפה נדחתה.';
      await loadSwaps();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function loadSupplyOrders() {
    errorBanner = '';
    try {
      supplyOrders = await api.getSupplyOrders();
    } catch (err) {
      supplyOrders = [];
      errorBanner = err.message;
    }
  }

  async function handleCreateOrder() {
    clearAlerts();
    try {
      await api.createSupplyOrder({
        createdByUserId: $currentUser?.userId ?? 0,
        itemsSummary: orderItemsSummary,
        notes: orderNotes || null
      });
      orderItemsSummary = '';
      orderNotes = '';
      successBanner = 'הזמנת המלאי נוצרה ונשמרה במסד הנתונים!';
      await loadSupplyOrders();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function handleUpdateOrderStatus(orderId, status) {
    clearAlerts();
    try {
      await api.updateSupplyOrderStatus(orderId, status);
      successBanner = `סטטוס הזמנה #${orderId} עודכן ל-${status}.`;
      await loadSupplyOrders();
    } catch (err) {
      errorBanner = err.message;
    }
  }

  async function loadAdminPanel() {
    errorBanner = '';
    try {
      const [stats, users] = await Promise.all([
        api.getAdminStats(),
        api.getAllUsers()
      ]);
      adminStats = stats;
      adminUsers = users;
    } catch (err) {
      adminStats = null;
      adminUsers = [];
      errorBanner = err.message;
    }
  }

  function formatDate(val) {
    if (!val) return '';
    return new Date(val).toLocaleDateString('he-IL');
  }
</script>

<header class="navbar">
  <div class="brand">🍔 Shiftly — פורטל אינטרנט</div>

  <nav class="nav-links">
    <button class="nav-btn" class:active={activeTab === 'auth'} on:click={() => navigate('auth')}>
      התחברות / הרשמה
    </button>
    <button class="nav-btn" class:active={activeTab === 'availabilities'} on:click={() => navigate('availabilities')}>
      זמינות משמרות
    </button>
    <button class="nav-btn" class:active={activeTab === 'swaps'} on:click={() => navigate('swaps')}>
      חילופי משמרות
    </button>
    <button class="nav-btn" class:active={activeTab === 'orders'} on:click={() => navigate('orders')}>
      הזמנות מלאי
    </button>
    <button class="nav-btn" class:active={activeTab === 'admin'} on:click={() => navigate('admin')}>
      פאנל ניהול
    </button>
  </nav>

  <div class="user-bar">
    {#if $currentUser}
      <span>{$currentUser.fullName}</span>
      <span class="badge">{$currentUser.roleName}</span>
      <button class="btn btn-danger btn-sm" on:click={handleLogout}>התנתק</button>
    {:else}
      <span>מצב אורח</span>
      <span class="badge">Guest (ללא Token)</span>
      <button class="btn btn-secondary btn-sm" on:click={() => navigate('auth')}>התחבר</button>
    {/if}
  </div>
</header>

<main class="container">
  {#if errorBanner}
    <div class="alert-error" role="alert">
      <span>🚫 {errorBanner}</span>
      <button class="btn btn-secondary btn-sm" on:click={() => (errorBanner = '')}>סגור</button>
    </div>
  {/if}

  {#if successBanner}
    <div class="alert-success" role="status">
      ✅ {successBanner}
    </div>
  {/if}

  {#if activeTab === 'auth'}
    <div class="grid-2">
      <section class="card">
        <h2>כניסה למערכת</h2>
        <form on:submit|preventDefault={handleLogin}>
          <div class="form-group">
            <label for="login-user">שם משתמש</label>
            <input id="login-user" bind:value={loginUsername} placeholder="admin / shiftmgr / worker1" required />
          </div>
          <div class="form-group">
            <label for="login-pass">סיסמה</label>
            <input id="login-pass" type="password" bind:value={loginPassword} placeholder="הזן סיסמה" required />
          </div>
          <div class="actions-row">
            <button type="submit" class="btn btn-primary">התחבר למערכת</button>
            <button type="button" class="btn btn-secondary" on:click={enterGuestMode}>
              כניסה כאורח (ללא Token)
            </button>
          </div>
        </form>
      </section>

      <section class="card">
        <h2>הרשמת עובד חדש</h2>
        <form on:submit|preventDefault={handleRegister}>
          <div class="form-group">
            <label for="reg-user">שם משתמש</label>
            <input id="reg-user" bind:value={regUsername} required />
          </div>
          <div class="form-group">
            <label for="reg-pass">סיסמה (מינימום 6 תווים)</label>
            <input id="reg-pass" type="password" bind:value={regPassword} minlength="6" required />
          </div>
          <div class="form-group">
            <label for="reg-name">שם מלא</label>
            <input id="reg-name" bind:value={regFullName} required />
          </div>
          <div class="form-group">
            <label for="reg-email">אימייל</label>
            <input id="reg-email" type="email" bind:value={regEmail} required />
          </div>
          <div class="form-group">
            <label for="reg-phone">טלפון</label>
            <input id="reg-phone" bind:value={regPhone} />
          </div>
          <button type="submit" class="btn btn-primary">הירשם כעובד (Worker)</button>
        </form>
      </section>
    </div>
  {/if}

  {#if activeTab === 'availabilities'}
    <div class="grid-2">
      <section class="card">
        <h2>הגשת זמינות למשמרת</h2>
        <form on:submit|preventDefault={handleSubmitAvailability}>
          <div class="form-group">
            <label for="avail-date">תאריך יעד</label>
            <input id="avail-date" type="date" bind:value={availDate} required />
          </div>
          <div class="checkbox-row">
            <label><input type="checkbox" bind:checked={canWorkMorning} /> משמרת בוקר</label>
            <label><input type="checkbox" bind:checked={canWorkEvening} /> משמרת ערב</label>
          </div>
          <div class="form-group">
            <label for="avail-notes">הערות למנהל</label>
            <textarea id="avail-notes" rows="3" bind:value={availNotes} placeholder="לדוגמה: זמין בוקר בלבד"></textarea>
          </div>
          <button type="submit" class="btn btn-primary">שלח אילוץ זמינות</button>
        </form>
      </section>

      <section class="card">
        <div class="actions-row" style="justify-content: space-between; align-items: center; margin-bottom: 0.75rem;">
          <h2 style="margin: 0;">זמינויות הסניף</h2>
          <button class="btn btn-secondary btn-sm" on:click={loadAvailabilities}>🔄 רענן</button>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>עובד</th>
                <th>תאריך</th>
                <th>בוקר</th>
                <th>ערב</th>
                <th>הערות</th>
                <th>סטטוס</th>
              </tr>
            </thead>
            <tbody>
              {#each availabilities as a}
                <tr>
                  <td>{a.workerName}</td>
                  <td>{formatDate(a.targetDate)}</td>
                  <td>{a.canWorkMorning ? '✔' : '—'}</td>
                  <td>{a.canWorkEvening ? '✔' : '—'}</td>
                  <td>{a.notes || ''}</td>
                  <td><span class="badge">{a.status}</span></td>
                </tr>
              {:else}
                <tr><td colspan="6">אין נתוני זמינות להצגה.</td></tr>
              {/each}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  {/if}

  {#if activeTab === 'swaps'}
    <div class="grid-2">
      <section class="card">
        <h2>יצירת בקשת החלפת משמרת (Worker)</h2>
        <form on:submit|preventDefault={handleCreateSwap}>
          <div class="form-group">
            <label for="swap-assign">בחר משמרת משובצת</label>
            <select id="swap-assign" bind:value={selectedAssignmentId}>
              {#each myAssignments as item}
                <option value={String(item.assignmentId)}>
                  #{item.assignmentId} — {formatDate(item.shiftDate)} ({item.shiftType})
                </option>
              {/each}
            </select>
          </div>
          <div class="form-group">
            <label for="swap-target">בחר עובד מחליף</label>
            <select id="swap-target" bind:value={selectedTargetUserId}>
              {#each coworkers as w}
                <option value={String(w.userId)}>{w.fullName} ({w.username})</option>
              {/each}
            </select>
          </div>
          <div class="form-group">
            <label for="swap-reason">סיבת ההחלפה</label>
            <input id="swap-reason" bind:value={swapReason} placeholder="מינימום 3 תווים" required />
          </div>
          <button type="submit" class="btn btn-primary">שלח בקשת החלפה</button>
        </form>
      </section>

      <section class="card">
        <div class="actions-row" style="justify-content: space-between; align-items: center; margin-bottom: 0.75rem;">
          <h2 style="margin: 0;">בקשות החלפה ממתינות (אישור מנהל)</h2>
          <button class="btn btn-secondary btn-sm" on:click={loadSwaps}>🔄 רענן</button>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>מבקש</th>
                <th>מחליף</th>
                <th>תאריך</th>
                <th>סיבה</th>
                <th>פעולות</th>
              </tr>
            </thead>
            <tbody>
              {#each pendingSwaps as s}
                <tr>
                  <td>{s.swapId}</td>
                  <td>{s.requesterName}</td>
                  <td>{s.targetWorkerName}</td>
                  <td>{formatDate(s.shiftDate)}</td>
                  <td>{s.reason}</td>
                  <td class="actions-row">
                    <button class="btn btn-success btn-sm" on:click={() => handleReviewSwap(s.swapId, true)}>אשר</button>
                    <button class="btn btn-danger btn-sm" on:click={() => handleReviewSwap(s.swapId, false)}>דחה</button>
                  </td>
                </tr>
              {:else}
                <tr><td colspan="6">אין בקשות החלפה ממתינות או שאין הרשאת צפייה.</td></tr>
              {/each}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  {/if}

  {#if activeTab === 'orders'}
    <div class="grid-2">
      <section class="card">
        <h2>יצירת הזמנת מלאי</h2>
        <form on:submit|preventDefault={handleCreateOrder}>
          <div class="form-group">
            <label for="order-items">פירוט פריטים וכמויות</label>
            <textarea id="order-items" rows="3" bind:value={orderItemsSummary} required></textarea>
          </div>
          <div class="form-group">
            <label for="order-notes">הערות לספק</label>
            <input id="order-notes" bind:value={orderNotes} />
          </div>
          <button type="submit" class="btn btn-primary">צור הזמנת מלאי</button>
        </form>
      </section>

      <section class="card">
        <div class="actions-row" style="justify-content: space-between; align-items: center; margin-bottom: 0.75rem;">
          <h2 style="margin: 0;">רשימת הזמנות מלאי</h2>
          <button class="btn btn-secondary btn-sm" on:click={loadSupplyOrders}>🔄 רענן</button>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>מנהל מזמין</th>
                <th>פריטים</th>
                <th>סטטוס</th>
                <th>פעולות</th>
              </tr>
            </thead>
            <tbody>
              {#each supplyOrders as o}
                <tr>
                  <td>{o.orderId}</td>
                  <td>{o.managerName}</td>
                  <td>{o.itemsSummary}</td>
                  <td><span class="badge">{o.status}</span></td>
                  <td class="actions-row">
                    <button class="btn btn-success btn-sm" on:click={() => handleUpdateOrderStatus(o.orderId, 'Delivered')}>
                      סמן כנמסר
                    </button>
                    <button class="btn btn-danger btn-sm" on:click={() => handleUpdateOrderStatus(o.orderId, 'Cancelled')}>
                      בטל
                    </button>
                  </td>
                </tr>
              {:else}
                <tr><td colspan="5">אין הזמנות להצגה או שאין הרשאת מנהל.</td></tr>
              {/each}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  {/if}

  {#if activeTab === 'admin'}
    <section class="card" style="margin-bottom: 1.25rem;">
      <div class="actions-row" style="justify-content: space-between; align-items: center;">
        <h2 style="margin: 0;">פאנל ניהול ומשתמשים (HRAdmin בלבד)</h2>
        <button class="btn btn-secondary btn-sm" on:click={loadAdminPanel}>🔄 רענן נתוני ניהול</button>
      </div>
    </section>

    {#if adminStats}
      <div class="stats-grid">
        <div class="card">
          <div>עובדים פעילים</div>
          <div class="stat-value">{adminStats.activeWorkersCount}</div>
        </div>
        <div class="card">
          <div>אילוצים ממתינים</div>
          <div class="stat-value">{adminStats.pendingAvailabilitiesCount}</div>
        </div>
        <div class="card">
          <div>בקשות בוקר</div>
          <div class="stat-value">{adminStats.morningRequestsCount}</div>
        </div>
        <div class="card">
          <div>משמרות מוגדרות</div>
          <div class="stat-value">{adminStats.definedShiftsCount}</div>
        </div>
      </div>
    {/if}

    <section class="card">
      <h3>רשימת עובדי הסניף</h3>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>מזהה</th>
              <th>שם משתמש</th>
              <th>שם מלא</th>
              <th>אימייל</th>
              <th>תפקיד</th>
              <th>פעיל</th>
            </tr>
          </thead>
          <tbody>
            {#each adminUsers as u}
              <tr>
                <td>{u.userId}</td>
                <td>{u.username}</td>
                <td>{u.fullName}</td>
                <td>{u.email}</td>
                <td><span class="badge">{u.roleName}</span></td>
                <td>{u.isActive ? '✔' : '✖'}</td>
              </tr>
            {:else}
              <tr><td colspan="6">אין נתונים להצגה (מוגן להרשאת HRAdmin בלבד).</td></tr>
            {/each}
          </tbody>
        </table>
      </div>
    </section>
  {/if}
</main>
