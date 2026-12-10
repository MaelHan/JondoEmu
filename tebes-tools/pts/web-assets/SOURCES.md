# Sources visuelles du portail PTS

Référence inspectée le 10 décembre 2026 : https://www.dofus.com/fr/mmorpg/decouvrir

La page renvoie au préhome Unity. Son HTML et ses assets ont été récupérés directement sur les domaines publics officiels, sans session. Aucun script du site officiel n'a été exécuté.

CSS de référence : https://static.ankama.com/dofus/ng/modules/misc/prehome/unity/prehome.css

## Images

- `hero.webp` : forêt éclairée par le soleil, 1920 × 1080, image extraite à 8,000 s de la vidéo officielle `assets/videos/header.mp4`.
- `scene-secondary.webp` : port du jeu, 1920 × 1080, image extraite à 5,000 s de la même vidéo.
- `texture.jpg` : fond sombre et sol de pierre de la section des classes, original `assets/imgs/bg5.jpg`, 2400 × 760, non modifié.

Vidéo source : https://static.ankama.com/dofus/ng/modules/misc/prehome/unity/assets/videos/header.mp4

Les images WebP conservent les dimensions et la composition des images vidéo. Seuls l'extraction d'une image fixe et l'encodage WebP qualité 90 ont été appliqués ; aucun texte, bouton, recadrage, dessin ou recoloriage n'a été ajouté. Elles ont été inspectées visuellement pour éviter tout texte ou interface incrustés.

Les fonds de section officiels sont sombres. Le titre de référence utilise Rowdies Regular ; les paragraphes utilisent Lexend avec un ivoire #d6ccbd. Les titres de section sont 36/42 px, puis 42/46 px sur grand écran.

## Polices exactes du site

- `title.ttf` : `assets/fonts/rowdies-regular.ttf`, Rowdies Regular, graisse 400.
- `title-bold.ttf` : `assets/fonts/rowdies-bold.ttf`, Rowdies Bold, graisse 700.
- `text.ttf` : `assets/fonts/lexend.ttf`, Lexend variable, axe de graisse 100 à 900.

Les fichiers TTF sont conservés à l'identique. Ils contiennent les accents FR/EN/ES. Les fichiers de licence SIL OFL 1.1 sont inclus. Les métadonnées des fichiers indiquent respectivement The Rowdies Project Authors (2018) et The Lexend Project Authors (2019).

Exemple de déclaration :

```css
@font-face {
  font-family: "PTS Rowdies";
  src: url("/assets/pts/title.ttf") format("truetype");
  font-weight: 400;
  font-style: normal;
  font-display: swap;
}
@font-face {
  font-family: "PTS Rowdies";
  src: url("/assets/pts/title-bold.ttf") format("truetype");
  font-weight: 700;
  font-style: normal;
  font-display: swap;
}
@font-face {
  font-family: "PTS Lexend";
  src: url("/assets/pts/text.ttf") format("truetype");
  font-weight: 100 900;
  font-style: normal;
  font-display: swap;
}
```

Les noms d'origine, URL exactes, tailles, transformations et SHA-256 sont conservés dans `provenance.json`. La copie du kit et celle du worktree ont été comparées octet pour octet.

Le portail garde l'identité Dofus Infinite PTS et indique son caractère communautaire indépendant. Crédit prévu : « Univers et visuels DOFUS : © Ankama ».

## Logo fourni

Le logo de l’en-tête, `dofus-logo.webp`, est l’image `image(1).webp` fournie directement par le propriétaire du projet le 10 décembre 2026 pour remplacer le symbole provisoire. Le fichier WebP est conservé à l’identique (435 × 397 pixels, 42 518 octets), avec sa transparence ; seule sa taille d’affichage est adaptée par CSS sur ordinateur et mobile.
