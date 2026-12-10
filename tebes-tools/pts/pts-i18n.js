/* Dofus Infinite PTS: all player-facing translations live here.
 * No framework, third-party requests or account data. The HTML keeps a French
 * fallback; release metadata and download URL remain on its root element.
 */
(() => {
  'use strict';

  const translations = {
    fr: {
      pageTitle: 'Dofus Infinite — Serveur de test',
      description: 'Rejoignez le PTS Dofus Infinite. Téléchargez le kit Windows, utilisez votre client compatible et participez aux prochaines mises à jour.',
      skip: 'Aller au contenu',
      brandSubtitle: 'Serveur de test public',
      languageGroup: 'Langue de la page',
      chooseFr: 'Afficher la page en français',
      chooseEn: 'Afficher la page en anglais',
      chooseEs: 'Afficher la page en espagnol',
      languageChanged: 'Langue de la page : français.',
      navStart: 'Comment jouer',
      navReport: 'Signaler un bug',
      navigationLabel: 'Navigation principale',
      statusNeutral: 'Serveur de test public',
      available: 'PTS disponible',
      statusMaintenance: 'Maintenance en cours',
      statusUnavailable: 'PTS indisponible',
      statusUnknown: 'Statut indisponible',
      heroEyebrow: 'Le Monde des Douze vous attend',
      heroSubtitle: 'Serveur de test',
      heroLead: 'Explorez les prochaines mises à jour, testez les quêtes et les combats, puis partagez vos retours pour nous aider à améliorer le jeu.',
      download: 'Télécharger le kit PTS',
      report: 'Signaler un bug',
      downloadMeta: 'Windows 64 bits · ZIP de {size} Mio',
      downloadRequirement: 'Client compatible déjà installé requis',
      readinessLabel: 'Avant de commencer',
      readinessTitle: 'Préparez votre aventure.',
      readinessLead: 'Il vous faut un <strong>client Dofus compatible, avec MelonLoader déjà installé</strong>. Le kit contient le launcher et ses modules de démarrage ; <strong>le jeu et MelonLoader ne sont pas inclus</strong>.',
      readinessNote: 'Le launcher du kit est déjà configuré pour le PTS. Aucune adresse ni configuration réseau à modifier.',
      readinessBadge: 'Votre client + le kit PTS',
      stepsEyebrow: 'À vous de jouer',
      stepsTitle: 'Rejoignez les tests en 3 étapes.',
      stepsLead: 'Un kit prêt à lancer, un client compatible et les nouveautés à tester.',
      step1Title: 'Récupérez le kit',
      step1Body: 'Téléchargez le ZIP Windows, puis <strong>décompressez-le entièrement</strong> dans le dossier de votre choix.',
      step2Title: 'Ouvrez le launcher PTS',
      step2Body: '<strong>Fermez les autres launchers Jondo</strong>, puis ouvrez <code>Lancer-PTS.cmd</code> dans le dossier <code>DofusInfinite-PTS</code>. Si votre jeu n’est pas détecté, ouvrez <strong>OPTIONS</strong> et sélectionnez son fichier <code>Dofus.exe</code>.',
      step3Title: 'Entrez dans Tal Kasha',
      step3Body: 'Créez votre compte de test ou connectez-vous dans le launcher. Lancez le jeu, puis choisissez <strong>Tal Kasha</strong>. Gardez le launcher ouvert pendant la partie : il maintient la connexion au PTS.',
      feedbackEyebrow: 'Chaque retour compte',
      feedbackTitle: 'Un bug repéré ? À nous de jouer.',
      feedbackBody: 'Le formulaire GitHub est prérempli avec la version du PTS. Décrivez les étapes pour reproduire le problème et ajoutez une capture si elle aide à comprendre. Un compte GitHub est nécessaire.',
      testingTitle: 'Une progression dédiée aux tests',
      testingBody: 'Des bugs et des maintenances peuvent survenir. Les personnages et leur progression pourront être réinitialisés pendant le PTS.',
      maintenanceTitle: 'Le temps d’une mise à jour',
      maintenanceBody: 'L’accès au PTS peut être interrompu pendant les mises à jour. Si une maintenance est annoncée, réessayez un peu plus tard.',
      footerProject: 'Serveur de test communautaire indépendant.',
      footerCredit: 'Univers et visuels DOFUS : © Ankama.',
      versionLabel: 'Version',
      reportTitle: '[PTS] Résumé du problème',
      reportBody: '**Version PTS :** {version}\n**Personnage :** classe et niveau (sans nom réel ni identifiant de compte)\n**Zone / carte :**\n**Quête / étape :**\n**Date et heure (avec fuseau horaire) :**\n\n## Étapes pour reproduire\n1.\n2.\n3.\n\n## Résultat attendu\n\n## Résultat observé\n\n## Fréquence\nToujours / Parfois / Une fois\n\n## Captures ou journaux\nAjoutez une capture ou un extrait de journal anonymisé.\nNe joignez aucun mot de passe, jeton, clé privée ou renseignement personnel.\n\n## Catégorie\nQuête / Combat / Progression / Monde / Launcher / Régression / Autre\n'
    },
    en: {
      pageTitle: 'Dofus Infinite — Public Test Server',
      description: 'Join the Dofus Infinite PTS. Download the Windows kit, use your compatible client and help test upcoming updates.',
      skip: 'Skip to content',
      brandSubtitle: 'Public Test Server',
      languageGroup: 'Page language',
      chooseFr: 'Read this page in French',
      chooseEn: 'Read this page in English',
      chooseEs: 'Read this page in Spanish',
      languageChanged: 'Page language: English.',
      navStart: 'How to play',
      navReport: 'Report a bug',
      navigationLabel: 'Main navigation',
      statusNeutral: 'Public test server',
      available: 'PTS available',
      statusMaintenance: 'Under maintenance',
      statusUnavailable: 'PTS unavailable',
      statusUnknown: 'Status unavailable',
      heroEyebrow: 'The World of Twelve awaits',
      heroSubtitle: 'Public Test Server',
      heroLead: 'Explore upcoming updates, test quests and combat, then share your feedback to help us improve the game.',
      download: 'Download the PTS kit',
      report: 'Report a bug',
      downloadMeta: 'Windows 64-bit · {size} MiB ZIP',
      downloadRequirement: 'A compatible client must already be installed',
      readinessLabel: 'Before you begin',
      readinessTitle: 'Get ready for adventure.',
      readinessLead: 'You need a <strong>compatible Dofus client with MelonLoader already installed</strong>. The kit contains the launcher and its startup modules; <strong>the game and MelonLoader are not included</strong>.',
      readinessNote: 'The kit’s launcher is already configured for the PTS. No server address or network settings to change.',
      readinessBadge: 'Your client + the PTS kit',
      stepsEyebrow: 'Your turn to play',
      stepsTitle: 'Join the test in 3 steps.',
      stepsLead: 'A ready-to-use kit, a compatible client and new content to test.',
      step1Title: 'Get the kit',
      step1Body: 'Download the Windows ZIP, then <strong>extract all its files</strong> into a folder of your choice.',
      step2Title: 'Open the PTS launcher',
      step2Body: '<strong>Close any other Jondo launchers</strong>, then open <code>Lancer-PTS.cmd</code> in the <code>DofusInfinite-PTS</code> folder. If your game is not detected, open the <strong>OPTIONS</strong> tab and select its <code>Dofus.exe</code> file.',
      step3Title: 'Enter Tal Kasha',
      step3Body: 'Create a test account or sign in through the launcher. Start the game, then select <strong>Tal Kasha</strong>. Keep the launcher open while playing: it keeps your client connected to the PTS.',
      feedbackEyebrow: 'Every report helps',
      feedbackTitle: 'Found a bug? Let us take it from here.',
      feedbackBody: 'The GitHub form is prefilled with the PTS version. Describe the steps to reproduce the problem and add a screenshot if it helps. You need a GitHub account.',
      testingTitle: 'Progress on the test server',
      testingBody: 'Bugs and maintenance may occur. Characters and their progress may be reset during the PTS.',
      maintenanceTitle: 'Time for an update',
      maintenanceBody: 'Access to the PTS may be interrupted during updates. If maintenance has been announced, try again a little later.',
      footerProject: 'Independent community test server.',
      footerCredit: 'DOFUS universe and artwork: © Ankama.',
      versionLabel: 'Version',
      reportTitle: '[PTS] Bug summary',
      reportBody: '**PTS version:** {version}\n**Character:** class and level (no real name or account ID)\n**Area / map:**\n**Quest / step:**\n**Date and time (with time zone):**\n\n## Steps to reproduce\n1.\n2.\n3.\n\n## Expected result\n\n## Actual result\n\n## Frequency\nAlways / Sometimes / Once\n\n## Screenshots or logs\nAdd a screenshot or an anonymized log excerpt.\nDo not include passwords, tokens, private keys or personal information.\n\n## Category\nQuest / Combat / Progression / World / Launcher / Regression / Other\n'
    },
    es: {
      pageTitle: 'Dofus Infinite — Servidor de pruebas',
      description: 'Únete al PTS de Dofus Infinite. Descarga el kit para Windows, utiliza tu cliente compatible y participa en las pruebas de las próximas actualizaciones.',
      skip: 'Ir al contenido',
      brandSubtitle: 'Servidor público de pruebas',
      languageGroup: 'Idioma de la página',
      chooseFr: 'Ver esta página en francés',
      chooseEn: 'Ver esta página en inglés',
      chooseEs: 'Ver esta página en español',
      languageChanged: 'Idioma de la página: español.',
      navStart: 'Cómo jugar',
      navReport: 'Reportar un error',
      navigationLabel: 'Navegación principal',
      statusNeutral: 'Servidor público de pruebas',
      available: 'PTS disponible',
      statusMaintenance: 'En mantenimiento',
      statusUnavailable: 'PTS no disponible',
      statusUnknown: 'Estado no disponible',
      heroEyebrow: 'El Mundo de los Doce te espera',
      heroSubtitle: 'Servidor de pruebas',
      heroLead: 'Explora las próximas actualizaciones, prueba las misiones y los combates, y comparte tus comentarios para ayudarnos a mejorar el juego.',
      download: 'Descargar el kit del PTS',
      report: 'Reportar un error',
      downloadMeta: 'Windows de 64 bits · ZIP de {size} MiB',
      downloadRequirement: 'Debes tener un cliente compatible instalado',
      readinessLabel: 'Antes de empezar',
      readinessTitle: 'Prepárate para la aventura.',
      readinessLead: 'Necesitas un <strong>cliente de Dofus compatible con este PTS, con MelonLoader ya instalado</strong>. El kit contiene el lanzador y sus módulos de inicio; <strong>el juego y MelonLoader no están incluidos</strong>.',
      readinessNote: 'El lanzador del kit ya está configurado para el PTS. No tienes que cambiar la dirección del servidor ni los ajustes de red.',
      readinessBadge: 'Tu cliente + el kit del PTS',
      stepsEyebrow: 'Te toca jugar',
      stepsTitle: 'Únete a las pruebas en 3 pasos.',
      stepsLead: 'Un kit listo para usar, un cliente compatible y novedades que probar.',
      step1Title: 'Consigue el kit',
      step1Body: 'Descarga el ZIP para Windows y <strong>extrae todos sus archivos</strong> en la carpeta que prefieras.',
      step2Title: 'Abre el lanzador del PTS',
      step2Body: '<strong>Cierra los demás lanzadores de Jondo</strong> y abre <code>Lancer-PTS.cmd</code> en la carpeta <code>DofusInfinite-PTS</code>. Si no se detecta el juego, abre la pestaña <strong>OPTIONS</strong> y selecciona el archivo <code>Dofus.exe</code> de tu cliente.',
      step3Title: 'Entra en Tal Kasha',
      step3Body: 'Crea una cuenta de prueba o inicia sesión en el lanzador. Abre el juego y elige <strong>Tal Kasha</strong>. Mantén el lanzador abierto mientras juegas: mantiene la conexión de tu cliente con el PTS.',
      feedbackEyebrow: 'Cada informe cuenta',
      feedbackTitle: '¿Has encontrado un error? Nos toca actuar.',
      feedbackBody: 'El formulario de GitHub ya incluye la versión del PTS. Describe los pasos para reproducir el problema y añade una captura si ayuda a entenderlo. Necesitas una cuenta de GitHub.',
      testingTitle: 'Progreso dedicado a las pruebas',
      testingBody: 'Puede haber errores y periodos de mantenimiento. Los personajes y su progreso podrían reiniciarse durante el PTS.',
      maintenanceTitle: 'Una pausa para actualizar',
      maintenanceBody: 'El acceso al PTS puede interrumpirse durante las actualizaciones. Si se ha anunciado un mantenimiento, vuelve a intentarlo un poco más tarde.',
      footerProject: 'Servidor de pruebas comunitario independiente.',
      footerCredit: 'Universo e ilustraciones de DOFUS: © Ankama.',
      versionLabel: 'Versión',
      reportTitle: '[PTS] Resumen del error',
      reportBody: '**Versión del PTS:** {version}\n**Personaje:** clase y nivel (sin nombre real ni identificador de cuenta)\n**Zona / mapa:**\n**Misión / etapa:**\n**Fecha y hora (con zona horaria):**\n\n## Pasos para reproducirlo\n1.\n2.\n3.\n\n## Resultado esperado\n\n## Resultado observado\n\n## Frecuencia\nSiempre / A veces / Una vez\n\n## Capturas o registros\nAñade una captura o un fragmento de registro anonimizado.\nNo incluyas contraseñas, tokens, claves privadas ni datos personales.\n\n## Categoría\nMisión / Combate / Progreso / Mundo / Lanzador / Regresión / Otro\n'
    }
  };

  const root = document.documentElement;
  const storageKey = 'dofus-infinite-pts-language';
  const version = root.dataset.ptsVersion;
  const downloadMib = Number(root.dataset.downloadMib);
  const isSupported = (language) => Object.hasOwn(translations, language);
  let availability = { key: 'statusNeutral', state: 'neutral' };
  let statusRequestRunning = false;

  function renderAvailability() {
    const badge = document.getElementById('server-status');
    badge.textContent = translations[root.lang][availability.key];
    badge.dataset.state = availability.state;
  }

  async function checkAvailability() {
    if (statusRequestRunning || document.hidden) return;
    statusRequestRunning = true;
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), 5000);
    try {
      const response = await fetch('/api/estado', {
        headers: { Accept: 'application/json' }, cache: 'no-store',
        credentials: 'omit', signal: controller.signal
      });
      if (response.status === 503) availability = { key: 'statusMaintenance', state: 'maintenance' };
      else if (!response.ok) availability = { key: 'statusUnknown', state: 'unknown' };
      else {
        const health = await response.json();
        const fields = ['enLinea', 'base_', 'servicios', 'publicGateway'];
        if (!fields.every(key => typeof health[key] === 'boolean')) availability = { key: 'statusUnknown', state: 'unknown' };
        else if (fields.every(key => health[key] === true)) availability = { key: 'available', state: 'online' };
        else availability = { key: 'statusUnavailable', state: 'unavailable' };
      }
    } catch (_) {
      availability = { key: 'statusUnknown', state: 'unknown' };
    } finally {
      clearTimeout(timeout);
      statusRequestRunning = false;
      renderAvailability();
    }
  }

  function preferredLanguage() {
    const direct = new URL(location.href).searchParams.get('lang');
    if (isSupported(direct)) return direct;
    try {
      const saved = localStorage.getItem(storageKey);
      if (isSupported(saved)) return saved;
    } catch (_) { /* The page still works when browser storage is unavailable. */ }
    return 'fr';
  }

  function applyLanguage(language, updateAddress = false, announce = false) {
    if (!isSupported(language)) return;
    const copy = translations[language];
    const size = new Intl.NumberFormat(language, { minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(downloadMib);
    const format = (value) => value.replaceAll('{version}', version).replaceAll('{size}', size);
    document.title = copy.pageTitle;
    document.querySelector('meta[name="description"]').content = copy.description;
    root.lang = language;
    document.querySelectorAll('[data-i18n]').forEach((element) => {
      element.textContent = format(copy[element.dataset.i18n]);
    });
    document.querySelectorAll('[data-i18n-html]').forEach((element) => {
      // Only developer-authored strings above reach HTML; no URL/storage data.
      element.innerHTML = format(copy[element.dataset.i18nHtml]);
    });
    document.querySelectorAll('[data-i18n-aria-label]').forEach((element) => {
      element.setAttribute('aria-label', copy[element.dataset.i18nAriaLabel]);
    });
    document.querySelectorAll('[data-language]').forEach((button) => {
      button.setAttribute('aria-pressed', String(button.dataset.language === language));
    });
    const issue = new URL('https://github.com/MaelHan/JondoEmu/issues/new');
    issue.searchParams.set('title', copy.reportTitle);
    issue.searchParams.set('body', format(copy.reportBody));
    document.querySelectorAll('[data-report-link]').forEach((link) => { link.href = issue.href; });
    try { localStorage.setItem(storageKey, language); } catch (_) { /* Optional preference. */ }
    if (updateAddress) {
      const address = new URL(location.href);
      address.searchParams.set('lang', language);
      history.replaceState(history.state, '', address);
    }
    if (announce) document.getElementById('language-announcement').textContent = copy.languageChanged;
    renderAvailability();
  }

  document.querySelectorAll('[data-language]').forEach((button) => {
    button.addEventListener('click', () => applyLanguage(button.dataset.language, true, true));
  });
  window.addEventListener('popstate', () => applyLanguage(preferredLanguage()));
  document.addEventListener('visibilitychange', () => { if (!document.hidden) checkAvailability(); });
  applyLanguage(preferredLanguage());
  checkAvailability();
  setInterval(checkAvailability, 60000);
})();
