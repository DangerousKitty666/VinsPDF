VinsPDF 0.31 — 10 December 2026

Install VinsPDF-Setup-0.31.exe, or choose About > Check for updates. Setup installs
per user with PDF associations, shortcuts and uninstall. Updates replace the
installed app after download verification.

Viewing
- Click the original Home logo, + or Ctrl+O to open. Tabs have filename tooltips
  and an x; drag a tab outside the strip to move it into a separate window.
  Drag a tab onto another VinsPDF window to combine them, or choose Tools >
  Merge all windows here. Pending edits and undo history stay with each tab.
- Ctrl+N or File > New blank document creates A4/A3/Letter pages, with portrait
  or landscape orientation and 1-100 pages. The first save asks for a filename.
- Protected PDFs prompt for a password. Incorrect passwords can be retried;
  Cancel returns to Home. Passwords are retained only for the open session.
- Layout: single/two pages. F11: full screen. F9: left thumbnails. PAGES » opens
  a translucent three-column, three-row overview beside the button. Select a page or click
  outside to dismiss it.
- Page labels use PDF metadata (e.g. i, ii, 1, 2). Enter a label to jump, or #5
  for physical page 5. The total is the physical count. Printed numbering without
  PDF labels is not inferred from artwork.
- Wheel scrolls zoomed pages; each notch turns a page when it fits vertically.
  Editing locks wheel page changes. Ctrl+wheel zooms. Ctrl+0 fits page; Ctrl+2
  fits width. Middle-drag / Alt+drag pans.
- Search / Ctrl+F highlights matches. F3 / Shift+F3 or arrows navigate; Aa matches
  case. Results arrive progressively, up to 5,000 per search. Search needs text,
  not scanned/outlined letters. OCR is not included.
- Drag across text in view mode to select it. Ctrl+C copies; Ctrl+A selects all
  page text. Right-click offers Copy and Select all.
- Highlight works outside the editor: drag across text to add a yellow PDF
  annotation. Ctrl+Z undoes and Ctrl+S saves. Saved annotations are displayed;
  this is not a general editor for existing annotations.

Editing
- Ctrl+E opens the compact floating panel at 90% opacity. Drag EDIT to move it;
  Display adjusts opacity. Sections expand inside the panel.
- Select draws a marquee even over an item. Drag a selected centre handle to
  move, edge/corner handles to resize, or the circular handle to rotate. Corners
  preserve proportions unless Shift is held; Shift rotation uses 15° steps.
  Pan moves the view. The Move selected tile has been removed.
- Double-click existing text or add text to type on the page. The thinner blue
  frame resizes. Font/text: family, size, bold/italic/underline/strike, colour and
  left/centre/right/justified alignment. Spacing sets characters, lines and
  paragraph gaps. Changes apply automatically after a short typing pause. Click
  outside, Ctrl+Enter or Esc finishes the text session; Ctrl+S saves the PDF.
  A finished session takes one document undo step. Font family, size, colour,
  bold, italic, underline and strike-through runs are retained. List items and
  explicit paragraph breaks are preserved; continuations keep their indentation.
  Select part of the text to format that selection. An unavailable PDF font is
  substituted with an installed supported font; exact font metrics can differ.
  Regenerating an edited page can also change original glyph spacing/kerning.
  Displayed text/path colours are preserved as RGB when regenerating a page.
- Similarly styled, aligned horizontal body text and nearby paragraphs group into
  one box. Paragraph breaks and wrapping survive font changes, saving and rotation.
  Text reflows inside that box; unrelated boxes/pages do not automatically move.
  Turn off Recognise paragraphs for individual objects. Recognition is geometric
  and cannot perfectly infer every PDF's structure.
- Ctrl+C/Ctrl+X/Ctrl+V copy, cut and paste selected text/image objects, including
  between documents. Pasted text remains editable; Ctrl+Z undoes cut or paste.
  Text inputs keep their normal text clipboard behaviour. Plain text and images
  from other applications can also be pasted.
- Images: PNG/JPEG/BMP/TIFF. Grid updates live and is neither exported nor snapped.
  Headers/footers and named editor layers remain available. Layer names persist;
  visibility/locks are session aids, and saved PDFs include non-deleted groups.
  Ordinary nested Form XObjects are prepared lazily when editing starts, without
  rasterising the page. Shared uses become independent. Transparency/reference
  groups and inline-image streams remain intact and are not expanded for editing.
  This is not full optional-content layer authoring or nested CAD geometry editing.
- Undo preserves the camera. Recent matching view snapshots repaint immediately;
  the cache is limited to 32 MB per document. Evicted/changed views need rendering.
  Native work may finish after repaint.

Tools and saving
- Organise: drag thumbnails, rotate/remove. Save as creates a copy. Save later
  applies changes to this tab without writing the original. Closing then asks
  Save changes? Yes saves the original; No discards; Cancel keeps the tab open.
  Page organisation resets editing undo history.
- Extract accepts physical positions/ranges such as 1,3,5-8 or 5-1. Combine joins
  PDFs in the chosen order. Organise preserves metadata/page labels and retained
  page references; references to removed pages may no longer be useful. Extract
  and Combine may omit document-level bookmarks, forms and layer settings.
- Export: reduced editable PDF, reduced flattened PDF, PNG, JPEG, TIFF or BMP.
  Choose all/current/custom pages. Raster DPI: 72/96/120/150/200/300/600; JPEG
  quality and greyscale are available where applicable. Raster output is limited
  to 24 megapixels/page; use lower DPI for large sheets. Multiple images get
  ordered numbered filenames. Flattened output no longer has editable text.
- Editable export defaults to Strong: it reduces eligible opaque images at the
  chosen DPI/JPEG quality while retaining text and vector objects. Default 150 DPI,
  quality 70. This can reduce image detail; masked/transparent images are preserved.
  Fast and Thorough are lossless options. Thorough/Strong can take minutes on
  large PDFs. Already compressed files may barely shrink; the smaller valid result
  is kept. Strong does not rasterise pages.
- Print / Ctrl+P opens printer settings; pages fill the printer's printable
  area with their proportions preserved. Orientation follows each PDF page.
- Ctrl+S offers an edited copy on the first ordinary save; Ctrl+Shift+S is Save As.
  Organise > Save later explicitly targets the original. Closing changed tabs
  offers Save/Don't save/Cancel (Yes/No/Cancel for deferred organisation), including
  pending typed text. Failed/cancelled saves keep the document open. Saving reopens
  the PDF and clears undo history. Toolbar rotation is view-only; component and
  Organise rotations are saved.

Protected documents
- Saving, organising, extracting and PDF exports retain the original encryption
  and passwords. Editing, copying and printing follow the PDF permissions; an
  owner password can grant additional rights. Image exports are allowed only
  when copying is permitted, and image files do not have PDF encryption.
- Combining protected PDFs is not supported. Passwords containing a newline or
  NUL can be viewed if PDFium supports them, but cannot use QPDF editing tools.

Scope and privacy
Windows 10/11 x64, .NET Framework 4.8. PDFium and QPDF run locally; no Python or
browser is installed. QPDF starts only for relevant document tools. Only Check
for updates contacts GitHub; documents are not uploaded. OCR and form-field
editing are not included. Inline text approximates font metrics; the final render
after finishing the text session shows spacing/rotation.
The shared viewer raster cache is 96 MB; native pages, tabs and undo add memory.
Complex first renders still take time. App and installer are unsigned.
This software is based in part on the work of the Independent JPEG Group.
Source/notices: https://github.com/DangerousKitty666/VinsPDF
