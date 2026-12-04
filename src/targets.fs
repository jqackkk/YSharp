\ Y# Compiler - Cross-Platform Native UI Target Emitters
\ Targets: mac (Swift/SwiftUI), linux/bsd (GTK4 Vala), windows (C# WinUI 3)
\ Written in ANS Forth / Gforth

0 constant TARGET-MAC
1 constant TARGET-LINUX
2 constant TARGET-BSD
3 constant TARGET-WINDOWS

TARGET-MAC value app-target

\ ============================================================================
\ Shared Target Helpers
\ ============================================================================

: emit-indent ( n -- )
  0 ?do s"     " emit-str loop ;

: emit-escaped-str-literal { addr u -- }
  s\" \"" emit-str
  u 0 ?do
    addr i + c@ emit-escaped-byte
  loop
  s\" \"" emit-str ;

: emit-target-type { ty lang -- }
  lang TARGET-MAC = if
    ty TY-STR = if s" String" else s" Int" then emit-str
  else lang TARGET-WINDOWS = if
    ty TY-STR = if s" string" else s" long" then emit-str
  else
    \ Vala (Linux/BSD)
    ty TY-STR = if s" string" else s" int64" then emit-str
  then then ;

: emit-target-default { ty lang -- }
  ty TY-STR = if
    s\" \"\"" emit-str
  else
    s" 0" emit-str
  then ;

\ ============================================================================
\ 1. macOS Target: Swift / SwiftUI
\ ============================================================================

: emit-swift-bk-stmt { idx ind -- }
  bs-kind idx cells + @ { k }
  bs-lhs-a idx cells + @ { la }
  bs-lhs-u idx cells + @ { lu }
  bs-rhs-a idx cells + @ { ra }
  bs-rhs-u idx cells + @ { ru }
  bs-extra idx cells + @ { ex }

  k BKS-STORE = if
    ind emit-indent
    s" var " emit-str la lu emit-str s" : " emit-str
    ex TARGET-MAC emit-target-type
    s"  = " emit-str
    ru 0> if ra ru emit-str else ex TARGET-MAC emit-target-default then
    emit-nl exit
  then
  k BKS-ASSIGN = if
    ind emit-indent
    la lu emit-str s"  = " emit-str ra ru emit-str emit-nl exit
  then
  k BKS-PRINT = if
    ind emit-indent
    s" print(" emit-str ra ru emit-str s" )" emit-line exit
  then
  k BKS-RETURN = if
    ind emit-indent
    s" return " emit-str ra ru emit-str emit-nl exit
  then
  k BKS-CALL = if
    ind emit-indent
    la lu emit-str
    ru 0> if ra ru emit-str else s" ()" emit-str then
    emit-nl exit
  then
  k BKS-IF = if
    ind emit-indent
    s" if " emit-str ra ru emit-str s"  {" emit-line exit
  then
  k BKS-ELSE = if
    ind 1- emit-indent s" } else {" emit-line exit
  then
  k BKS-ENDIF = if
    ind 1- emit-indent s" }" emit-line exit
  then ;

: emit-swift-backend ( -- )
  s" final class YSharpBackend: ObservableObject {" emit-line
  av-count 0 ?do
    1 emit-indent
    av-const? i cells + @ if s" let " else s" @Published var " then emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str
    s" : " emit-str
    av-type i cells + @ TARGET-MAC emit-target-type
    s"  = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-MAC emit-target-default
    then
    emit-nl
  loop
  emit-nl
  bp-count 0 ?do
    1 emit-indent
    s" func " emit-str
    bp-name-a i cells + @ bp-name-u i cells + @ emit-str
    s" (" emit-str
    bp-pcnt i cells + @ { pc }
    pc 0 ?do
      j max-bk-params * i + { slot }
      i 0> if s" , " emit-str then
      s" _ " emit-str
      bp-pname-a slot cells + @ bp-pname-u slot cells + @ emit-str
      s" : " emit-str
      bp-pty slot cells + @ TARGET-MAC emit-target-type
    loop
    s" )" emit-str
    bp-ret-ty i cells + @ dup TY-VOID <> if
      s"  -> " emit-str TARGET-MAC emit-target-type
    else drop then
    s"  {" emit-line
    2 { cur-ind }
    bp-stmt-s i cells + @ { st }
    bp-stmt-n i cells + @ { cnt }
    cnt 0 ?do
      st i + { sidx }
      bs-kind sidx cells + @ BKS-ENDIF = if cur-ind 1- to cur-ind then
      sidx cur-ind emit-swift-bk-stmt
      bs-kind sidx cells + @ BKS-IF = if cur-ind 1+ to cur-ind then
    loop
    1 emit-indent s" }" emit-line
  loop
  s" }" emit-line emit-nl ;

: emit-swift-ui-elem { eidx -- }
  ue-kind eidx cells + @ { k }
  ue-text-a eidx cells + @ { ta }
  ue-text-u eidx cells + @ { tu }
  ue-extra-a eidx cells + @ { ea }
  ue-extra-u eidx cells + @ { eu }
  ue-src-kind eidx cells + @ { sk }
  ue-allow-open eidx cells + @ { allow-open? }

  k UI-TITLE = if
    4 emit-indent s" Text(" emit-str ta tu emit-escaped-str-literal
    s" ).font(.system(size: " emit-str style-title-size emit-num
    s" , weight: .bold))" emit-line exit
  then
  k UI-DIVIDER = if
    4 emit-indent s" Divider()" emit-line exit
  then
  k UI-TEXT = if
    4 emit-indent s" Text(" emit-str ta tu emit-escaped-str-literal
    s" ).font(.system(size: " emit-str style-font-size emit-num s" ))" emit-line exit
  then
  k UI-BUTTON = if
    4 emit-indent s" Button(" emit-str ta tu emit-escaped-str-literal
    s" ) { backend." emit-str ea eu emit-str s" () }" emit-line
    5 emit-indent s" .frame(minWidth: " emit-str style-btn-w emit-num
    s" , minHeight: " emit-str style-btn-h emit-num s" )" emit-line
    5 emit-indent s" .buttonStyle(.borderedProminent)" emit-line exit
  then
  k UI-INPUT = if
    4 emit-indent s" TextField(" emit-str ta tu emit-escaped-str-literal
    s" , text: $backend." emit-str ea eu emit-str s" ).textFieldStyle(.roundedBorder)" emit-line exit
  then
  k UI-SEGMENTED-LIST = if
    4 emit-indent s" YSharpSegmentedListView(items: " emit-str
    sk SRC-PATH = if
      s" listDirectory(" emit-str ea eu emit-escaped-str-literal s" )" emit-str
    else
      s" backend." emit-str ea eu emit-str s" ()" emit-str
    then
    s" , allowOpening: " emit-str
    allow-open? if s" true" else s" false" then emit-str
    s" )" emit-line exit
  then
  k UI-GRID = if
    ue-grid-cols eidx cells + @ { gcols }
    sk SRC-URL = if
      4 emit-indent s" YSharpRSSGridView(urlString: " emit-str
      ea eu emit-escaped-str-literal
      s" , columnsCount: " emit-str gcols emit-num s" )" emit-line exit
    then
    4 emit-indent s" YSharpGridView(items: " emit-str
    sk SRC-PATH = if
      s" listDirectory(" emit-str ea eu emit-escaped-str-literal s" )" emit-str
    else
      s" backend." emit-str ea eu emit-str s" ()" emit-str
    then
    s" , allowOpening: " emit-str
    allow-open? if s" true" else s" false" then emit-str
    s" , columnsCount: " emit-str gcols emit-num
    s" )" emit-line exit
  then
  k UI-PANE-EDITOR = if
    4 emit-indent s" YSharpPaneEditor(isMarkdown: " emit-str
    allow-open? if s" true" else s" false" then emit-str
    s" )" emit-line exit
  then ;

: emit-swift-card-overlay ( -- )
  card-count 0= if exit then
  s" struct YSharpCardOverlay: View {" emit-line
  s"     let cardIndex: Int" emit-line
  s"     @Binding var activeCardIndex: Int?" emit-line
  s"     var body: some View {" emit-line
  s"         ZStack {" emit-line
  s"             Color.black.opacity(0.35)" emit-line
  s"                 .ignoresSafeArea()" emit-line
  s"                 .onTapGesture { activeCardIndex = nil }" emit-line
  s"             VStack(spacing: 12) {" emit-line
  s"                 switch cardIndex {" emit-line
  card-count 0 ?do
    s"                 case " emit-str i emit-num s" :" emit-line
    card-img-u i cells + @ 0> if
      s"                     if let nsImg = NSImage(contentsOfFile: " emit-str
      card-img-a i cells + @ card-img-u i cells + @ emit-escaped-str-literal
      s" ) {" emit-line
      s"                         Image(nsImage: nsImg).resizable().scaledToFit().frame(maxHeight: 96)" emit-line
      s"                     } else {" emit-line
      s\"                         Image(systemName: \"info.circle.fill\").resizable().scaledToFit().frame(width: 56, height: 56).foregroundColor(.accentColor)" emit-line
      s"                     }" emit-line
    then
    card-head-u i cells + @ 0> if
      s"                     Text(" emit-str
      card-head-a i cells + @ card-head-u i cells + @ emit-escaped-str-literal
      s" ).font(.title2.bold())" emit-line
    then
    card-body-u i cells + @ 0> if
      s"                     Text(" emit-str
      card-body-a i cells + @ card-body-u i cells + @ emit-escaped-str-literal
      s" ).font(.body).foregroundColor(.secondary).multilineTextAlignment(.center)" emit-line
    then
  loop
  s"                 default: EmptyView()" emit-line
  s"                 }" emit-line
  s\"                 Button(\"Close\") { activeCardIndex = nil }" emit-line
  s"                     .keyboardShortcut(.cancelAction)" emit-line
  s"                     .buttonStyle(.borderedProminent)" emit-line
  s"                     .padding(.top, 6)" emit-line
  s"             }" emit-line
  s"             .padding(24)" emit-line
  s"             .frame(width: 340)" emit-line
  s"             .background(.ultraThickMaterial)" emit-line
  s"             .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))" emit-line
  s"             .shadow(color: .black.opacity(0.25), radius: 24, y: 10)" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl ;

: emit-swift-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> Swift/SwiftUI (macOS)" emit-line
  s" import SwiftUI" emit-line
  s" import AppKit" emit-line
  s" import UniformTypeIdentifiers" emit-line emit-nl

  s" struct YSharpEntry: Identifiable {" emit-line
  s"     let id = UUID()" emit-line
  s"     let name: String" emit-line
  s"     let path: String" emit-line
  s"     let icon: NSImage" emit-line
  s" }" emit-line emit-nl

  s" func listDirectory(_ path: String) -> [YSharpEntry] {" emit-line
  s"     let fm = FileManager.default" emit-line
  s"     guard let names = try? fm.contentsOfDirectory(atPath: path) else { return [] }" emit-line
  s\"     return names.filter { !$0.hasPrefix(\".\") }.sorted().map { name in" emit-line
  s"         let full = (path as NSString).appendingPathComponent(name)" emit-line
  s"         return YSharpEntry(name: name, path: full, icon: NSWorkspace.shared.icon(forFile: full))" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" func openNativeItem(_ path: String) {" emit-line
  s"     NSWorkspace.shared.open(URL(fileURLWithPath: path))" emit-line
  s" }" emit-line emit-nl

  s" func printSwiftUIView<V: View>(_ view: V) {" emit-line
  s"     let hosting = NSHostingView(rootView: view.frame(width: 640, height: 480).padding())" emit-line
  s"     hosting.frame = NSRect(x: 0, y: 0, width: 640, height: 480)" emit-line
  s"     hosting.layoutSubtreeIfNeeded()" emit-line
  s"     let op = NSPrintOperation(view: hosting)" emit-line
  s"     op.showsPrintPanel = true" emit-line
  s"     op.showsProgressPanel = true" emit-line
  s"     op.run()" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpSegmentedListView: View {" emit-line
  s"     let items: [YSharpEntry]" emit-line
  s"     let allowOpening: Bool" emit-line
  s"     var body: some View {" emit-line
  s"         List(items) { item in" emit-line
  s"             HStack(spacing: 10) {" emit-line
  s"                 Image(nsImage: item.icon).resizable().frame(width: 20, height: 20)" emit-line
  s"                 Text(item.name).font(.system(size: " emit-str style-font-size emit-num s" ))" emit-line
  s"                 Spacer()" emit-line
  s"             }" emit-line
  s"             .contentShape(Rectangle())" emit-line
  s"             .onTapGesture(count: 2) {" emit-line
  s"                 if allowOpening { openNativeItem(item.path) }" emit-line
  s"             }" emit-line
  s"         }" emit-line
  s"         .listStyle(.inset(alternatesRowBackgrounds: true))" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpGridView: View {" emit-line
  s"     let items: [YSharpEntry]" emit-line
  s"     let allowOpening: Bool" emit-line
  s"     let columnsCount: Int" emit-line
  s"     private var columns: [GridItem] {" emit-line
  s"         columnsCount > 0 ? Array(repeating: GridItem(.flexible(), spacing: 16), count: columnsCount) : [GridItem(.adaptive(minimum: 110), spacing: 16)]" emit-line
  s"     }" emit-line
  s"     var body: some View {" emit-line
  s"         ScrollView {" emit-line
  s"             LazyVGrid(columns: columns, spacing: 16) {" emit-line
  s"                 ForEach(items) { item in" emit-line
  s"                     VStack(spacing: 6) {" emit-line
  s"                         Image(nsImage: item.icon).resizable().frame(width: 56, height: 56)" emit-line
  s"                         Text(item.name).font(.system(size: 12)).lineLimit(2).multilineTextAlignment(.center)" emit-line
  s"                     }" emit-line
  s"                     .padding(8)" emit-line
  s"                     .contentShape(Rectangle())" emit-line
  s"                     .onTapGesture {" emit-line
  s"                         if allowOpening { openNativeItem(item.path) }" emit-line
  s"                     }" emit-line
  s"                 }" emit-line
  s"             }" emit-line
  s"             .padding(12)" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpRSSItem: Identifiable {" emit-line
  s"     let id = UUID()" emit-line
  s"     let title: String" emit-line
  s"     let link: String" emit-line
  s"     let summary: String" emit-line
  s" }" emit-line emit-nl

  s" final class YSharpRSSParser: NSObject, XMLParserDelegate {" emit-line
  s"     var items: [YSharpRSSItem] = []" emit-line
  s\"     private var curElem = \"\"; private var curTitle = \"\"; private var curLink = \"\"; private var curDesc = \"\"; private var inItem = false" emit-line
  s"     func parser(_ parser: XMLParser, didStartElement elementName: String, namespaceURI: String?, qualifiedName qName: String?, attributes attributeDict: [String: String] = [:]) {" emit-line
  s"         curElem = elementName" emit-line
  s\"         if elementName == \"item\" || elementName == \"entry\" { inItem = true; curTitle = \"\"; curLink = \"\"; curDesc = \"\" }" emit-line
  s"     }" emit-line
  s"     func parser(_ parser: XMLParser, foundCharacters string: String) {" emit-line
  s"         guard inItem else { return }" emit-line
  s\"         if curElem == \"title\" { curTitle += string }" emit-line
  s\"         else if curElem == \"link\" { curLink += string }" emit-line
  s\"         else if curElem == \"description\" || curElem == \"summary\" { curDesc += string }" emit-line
  s"     }" emit-line
  s"     func parser(_ parser: XMLParser, didEndElement elementName: String, namespaceURI: String?, qualifiedName qName: String?) {" emit-line
  s\"         if elementName == \"item\" || elementName == \"entry\" {" emit-line
  s"             items.append(YSharpRSSItem(title: curTitle.trimmingCharacters(in: .whitespacesAndNewlines), link: curLink.trimmingCharacters(in: .whitespacesAndNewlines), summary: curDesc.trimmingCharacters(in: .whitespacesAndNewlines)))" emit-line
  s"             inItem = false" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpRSSGridView: View {" emit-line
  s"     let urlString: String" emit-line
  s"     let columnsCount: Int" emit-line
  s"     @State private var items: [YSharpRSSItem] = []" emit-line
  s"     @State private var loading = true" emit-line
  s"     private var columns: [GridItem] {" emit-line
  s"         columnsCount > 0 ? Array(repeating: GridItem(.flexible(), spacing: 14), count: columnsCount) : [GridItem(.adaptive(minimum: 180), spacing: 14)]" emit-line
  s"     }" emit-line
  s"     var body: some View {" emit-line
  s"         ScrollView {" emit-line
  s\"             if loading { ProgressView(\"Loading feed...\").padding(24) }" emit-line
  s"             else {" emit-line
  s"                 LazyVGrid(columns: columns, spacing: 14) {" emit-line
  s"                     ForEach(items) { item in" emit-line
  s"                         VStack(alignment: .leading, spacing: 6) {" emit-line
  s"                             Text(item.title).font(.headline).lineLimit(3)" emit-line
  s"                             if !item.summary.isEmpty { Text(item.summary).font(.caption).foregroundColor(.secondary).lineLimit(3) }" emit-line
  s"                         }" emit-line
  s"                         .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)" emit-line
  s"                         .padding(12)" emit-line
  s"                         .background(Color(nsColor: .controlBackgroundColor))" emit-line
  s"                         .clipShape(RoundedRectangle(cornerRadius: 10, style: .continuous))" emit-line
  s"                         .onTapGesture { if let u = URL(string: item.link) { NSWorkspace.shared.open(u) } }" emit-line
  s"                     }" emit-line
  s"                 }.padding(8)" emit-line
  s"             }" emit-line
  s"         }" emit-line
  s"         .onAppear {" emit-line
  s"             guard let url = URL(string: urlString) else { loading = false; return }" emit-line
  s"             URLSession.shared.dataTask(with: url) { data, _, _ in" emit-line
  s"                 if let data = data {" emit-line
  s"                     let p = XMLParser(data: data); let d = YSharpRSSParser(); p.delegate = d; p.parse()" emit-line
  s"                     DispatchQueue.main.async { self.items = d.items; self.loading = false }" emit-line
  s"                 } else { DispatchQueue.main.async { self.loading = false } }" emit-line
  s"             }.resume()" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" final class YSharpEditorStore {" emit-line
  s"     static let shared = YSharpEditorStore()" emit-line
  s"     weak var activeTextView: NSTextView?" emit-line
  s" }" emit-line emit-nl

  s" func saveAsCurrentPane<V: View>(_ view: V) {" emit-line
  s"     let panel = NSSavePanel()" emit-line
  s\"     panel.title = \"Export / Save As\"" emit-line
  s\"     panel.nameFieldStringValue = \"Document\"" emit-line
  s"     let popup = NSPopUpButton(frame: NSRect(x: 0, y: 0, width: 200, height: 26), pullsDown: false)" emit-line
  takeout-md? takeout-pdf? or takeout-txt? or 0= if
    s\"     popup.addItems(withTitles: [\"Markdown (.md)\", \"PDF (.pdf)\", \"Plain Text (.txt)\"])" emit-line
  else
    takeout-md?  if s\"     popup.addItem(withTitle: \"Markdown (.md)\")" emit-line then
    takeout-pdf? if s\"     popup.addItem(withTitle: \"PDF (.pdf)\")" emit-line then
    takeout-txt? if s\"     popup.addItem(withTitle: \"Plain Text (.txt)\")" emit-line then
  then
  s\"     let acc = NSStackView(views: [NSTextField(labelWithString: \"Format:\"), popup])" emit-line
  s"     acc.orientation = .horizontal; acc.spacing = 8; acc.frame = NSRect(x: 0, y: 0, width: 280, height: 32)" emit-line
  s"     panel.accessoryView = acc" emit-line
  s"     guard panel.runModal() == .OK, var url = panel.url else { return }" emit-line
  s\"     let sel = popup.titleOfSelectedItem ?? \"Markdown (.md)\"" emit-line
  s\"     let ext = sel.contains(\"PDF\") ? \"pdf\" : (sel.contains(\"Plain Text\") ? \"txt\" : \"md\")" emit-line
  s"     if url.pathExtension.lowercased() != ext { url = url.deletingPathExtension().appendingPathExtension(ext) }" emit-line
  s\"     if ext == \"pdf\" {" emit-line
  s"         if let tv = YSharpEditorStore.shared.activeTextView {" emit-line
  s"             let data = tv.dataWithPDF(inside: tv.bounds)" emit-line
  s"             try? data.write(to: url)" emit-line
  s"         } else {" emit-line
  s"             let hosting = NSHostingView(rootView: view.frame(width: 640, height: 480).padding())" emit-line
  s"             hosting.frame = NSRect(x: 0, y: 0, width: 640, height: 480)" emit-line
  s"             hosting.layoutSubtreeIfNeeded()" emit-line
  s"             try? hosting.dataWithPDF(inside: hosting.bounds).write(to: url)" emit-line
  s"         }" emit-line
  s"     } else {" emit-line
  s\"         let text = YSharpEditorStore.shared.activeTextView?.string ?? \"\"" emit-line
  s"         try? text.write(to: url, atomically: true, encoding: .utf8)" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" struct YSharpPaneEditor: NSViewRepresentable {" emit-line
  s"     let isMarkdown: Bool" emit-line
  s"     func makeCoordinator() -> Coordinator { Coordinator(isMarkdown: isMarkdown) }" emit-line
  s"     func makeNSView(context: Context) -> NSScrollView {" emit-line
  s"         let scroll = NSTextView.scrollableTextView()" emit-line
  s"         let tv = scroll.documentView as! NSTextView" emit-line
  s"         tv.isRichText = true" emit-line
  s"         tv.usesFontPanel = true" emit-line
  s"         tv.allowsUndo = true" emit-line
  s"         tv.isAutomaticQuoteSubstitutionEnabled = false" emit-line
  s"         tv.font = NSFont.systemFont(ofSize: " emit-str style-font-size emit-num s" )" emit-line
  s"         tv.delegate = context.coordinator" emit-line
  s\"         tv.string = isMarkdown ? \"# Notes\\n\\nStart typing Markdown here...\" : \"\"" emit-line
  s"         YSharpEditorStore.shared.activeTextView = tv" emit-line
  s"         if isMarkdown { context.coordinator.applyMarkdown(to: tv) }" emit-line
  s"         return scroll" emit-line
  s"     }" emit-line
  s"     func updateNSView(_ nsView: NSScrollView, context: Context) {" emit-line
  s"         if let tv = nsView.documentView as? NSTextView { YSharpEditorStore.shared.activeTextView = tv }" emit-line
  s"     }" emit-line
  s"     final class Coordinator: NSObject, NSTextViewDelegate {" emit-line
  s"         let isMarkdown: Bool" emit-line
  s"         init(isMarkdown: Bool) { self.isMarkdown = isMarkdown }" emit-line
  s"         func textDidChange(_ notification: Notification) {" emit-line
  s"             guard isMarkdown, let tv = notification.object as? NSTextView else { return }" emit-line
  s"             applyMarkdown(to: tv)" emit-line
  s"         }" emit-line
  s"         func applyMarkdown(to tv: NSTextView) {" emit-line
  s"             guard let storage = tv.textStorage else { return }" emit-line
  s"             let sel = tv.selectedRange()" emit-line
  s"             let full = storage.string as NSString" emit-line
  s"             let baseFont = NSFont.systemFont(ofSize: " emit-str style-font-size emit-num s" )" emit-line
  s"             storage.beginEditing()" emit-line
  s"             var pos = 0" emit-line
  s"             while pos < full.length {" emit-line
  s"                 let lineRange = full.lineRange(for: NSRange(location: pos, length: 0))" emit-line
  s"                 let line = full.substring(with: lineRange)" emit-line
  s\"                 if line.hasPrefix(\"### \") { storage.addAttribute(.font, value: NSFont.boldSystemFont(ofSize: 16), range: lineRange) }" emit-line
  s\"                 else if line.hasPrefix(\"## \") { storage.addAttribute(.font, value: NSFont.boldSystemFont(ofSize: 19), range: lineRange) }" emit-line
  s\"                 else if line.hasPrefix(\"# \") { storage.addAttribute(.font, value: NSFont.boldSystemFont(ofSize: 24), range: lineRange) }" emit-line
  s"                 else { storage.addAttribute(.font, value: baseFont, range: lineRange) }" emit-line
  s"                 pos = NSMaxRange(lineRange)" emit-line
  s"             }" emit-line
  s\"             let boldRegex = try? NSRegularExpression(pattern: \"\\\\*\\\\*([^\\\\*]+)\\\\*\\\\*\")" emit-line
  s"             boldRegex?.enumerateMatches(in: storage.string, range: NSRange(location: 0, length: full.length)) { m, _, _ in" emit-line
  s"                 if let r = m?.range { storage.addAttribute(.font, value: NSFont.boldSystemFont(ofSize: " emit-str style-font-size emit-num s" ), range: r) }" emit-line
  s"             }" emit-line
  s\"             let codeRegex = try? NSRegularExpression(pattern: \"`([^`]+)`\")" emit-line
  s"             codeRegex?.enumerateMatches(in: storage.string, range: NSRange(location: 0, length: full.length)) { m, _, _ in" emit-line
  s"                 if let r = m?.range { storage.addAttribute(.font, value: NSFont.monospacedSystemFont(ofSize: " emit-str style-font-size emit-num s" , weight: .regular), range: r) }" emit-line
  s"             }" emit-line
  s"             storage.endEditing()" emit-line
  s"             if sel.location <= full.length { tv.setSelectedRange(sel) }" emit-line
  s"         }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  emit-swift-card-overlay
  emit-swift-backend

  style-accent-u 0> if
    s" extension Color {" emit-line
    s"     init(hex: String) {" emit-line
    s\"         let clean = hex.trimmingCharacters(in: CharacterSet(charactersIn: \"#\"))" emit-line
    s"         var rgb: UInt64 = 0" emit-line
    s"         Scanner(string: clean).scanHexInt64(&rgb)" emit-line
    s"         let r = Double((rgb >> 16) & 0xFF) / 255.0" emit-line
    s"         let g = Double((rgb >> 8) & 0xFF) / 255.0" emit-line
    s"         let b = Double(rgb & 0xFF) / 255.0" emit-line
    s"         self.init(red: r, green: g, blue: b)" emit-line
    s"     }" emit-line
    s" }" emit-line emit-nl
  then

  style-closing-immediate? if
    s" final class YSharpAppDelegate: NSObject, NSApplicationDelegate {" emit-line
    s"     func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }" emit-line
    s" }" emit-line emit-nl
  then

  s" final class YSharpNavState: ObservableObject {" emit-line
  sc-count 0> if
    s"     @Published var selectedTab: String? = " emit-str
    sc-label-a @ sc-label-u @ emit-escaped-str-literal emit-nl
    s"     @Published var tabHistory: [String] = [" emit-str
    sc-label-a @ sc-label-u @ emit-escaped-str-literal s" ]" emit-line
  else
    s"     @Published var selectedTab: String? = nil" emit-line
    s"     @Published var tabHistory: [String] = []" emit-line
  then
  s"     @Published var historyIndex: Int = 0" emit-line
  s"     @Published var alwaysOnTop: Bool = false" emit-line
  s"     private var isNavigatingHistory = false" emit-line
  s"     func onTabChanged(_ newTab: String?) {" emit-line
  s"         guard !isNavigatingHistory, let t = newTab else { return }" emit-line
  s"         if historyIndex < tabHistory.count - 1 { tabHistory = Array(tabHistory.prefix(historyIndex + 1)) }" emit-line
  s"         if tabHistory.last != t { tabHistory.append(t); historyIndex = tabHistory.count - 1 }" emit-line
  s"     }" emit-line
  s"     var canGoBack: Bool { historyIndex > 0 }" emit-line
  s"     var canGoForward: Bool { historyIndex < tabHistory.count - 1 }" emit-line
  s"     func goBack() {" emit-line
  s"         guard canGoBack else { return }" emit-line
  s"         isNavigatingHistory = true" emit-line
  s"         historyIndex -= 1" emit-line
  s"         selectedTab = tabHistory[historyIndex]" emit-line
  s"         isNavigatingHistory = false" emit-line
  s"     }" emit-line
  s"     func goForward() {" emit-line
  s"         guard canGoForward else { return }" emit-line
  s"         isNavigatingHistory = true" emit-line
  s"         historyIndex += 1" emit-line
  s"         selectedTab = tabHistory[historyIndex]" emit-line
  s"         isNavigatingHistory = false" emit-line
  s"     }" emit-line
  s"     func toggleAlwaysOnTop() {" emit-line
  s"         alwaysOnTop.toggle()" emit-line
  s"         NSApp.keyWindow?.level = alwaysOnTop ? .floating : .normal" emit-line
  s"     }" emit-line
  s"     init(initialTab: String? = nil) {" emit-line
  s"         self.selectedTab = initialTab" emit-line
  s"         if let t = initialTab { self.tabHistory = [t] }" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  win-count 0 ?do
    i { w }
    s" struct ContentView_" emit-str w emit-num s" : View {" emit-line
    s"     @Environment(\.openWindow) private var openWindow" emit-line
    s"     @StateObject private var backend = YSharpBackend()" emit-line
    s"     @ObservedObject var navState: YSharpNavState" emit-line
    s"     @State private var activeCardIndex: Int? = nil" emit-line
    s"     private let sidebarItems: [String] = [" emit-str
    false { need-comma? }
    sc-count 0 ?do
      sc-win i cells + @ w = if
        need-comma? if s" , " emit-str then
        sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
        true to need-comma?
      then
    loop
    s" ]" emit-line emit-nl

    s"     @ViewBuilder" emit-line
    s"     private var detailPaneView: some View {" emit-line
    s"         VStack(alignment: .leading, spacing: 12) {" emit-line
    s"             switch navState.selectedTab {" emit-line
    sc-count 0 ?do
      sc-win i cells + @ w = if
        s"             case " emit-str
        sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
        s" :" emit-line
        sc-elem-start i cells + @ { es }
        sc-elem-count i cells + @ { ec }
        ec 0 ?do
          es i + emit-swift-ui-elem
        loop
      then
    loop
    s"             default:" emit-line
    s\"                 Text(\"Select an item from the sidebar\").foregroundColor(.secondary)" emit-line
    s"             }" emit-line
    s"         }" emit-line
    s"         .padding(16)" emit-line
    s"         .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)" emit-line
    s"     }" emit-line emit-nl

    s"     var body: some View {" emit-line
    s"         ZStack {" emit-line
    s"             NavigationSplitView {" emit-line
    s"                 List(sidebarItems, id: \.self, selection: $navState.selectedTab) { item in" emit-line
    s\"                     Label(item, systemImage: item == \"Apps\" ? \"square.grid.2x2\" : (item == \"News\" ? \"newspaper\" : (item == \"TextEditor\" ? \"doc.text\" : \"folder\")))" emit-line
    s"                 }" emit-line
    s"                 .onChange(of: navState.selectedTab) { _, newVal in navState.onTabChanged(newVal) }" emit-line
    s"                 .navigationSplitViewColumnWidth(min: 160, ideal: " emit-str style-sidebar-w emit-num s" )" emit-line
    s"             } detail: {" emit-line
    s"                 detailPaneView" emit-line
    s"             }" emit-line
    s"             .toolbar {" emit-line
    s"                 ToolbarItemGroup(placement: .primaryAction) {" emit-line
    tb-count 0 ?do
      tb-win i cells + @ w = if
        s"                     Button(" emit-str
        tb-label-a i cells + @ tb-label-u i cells + @ emit-escaped-str-literal
        s" ) {" emit-line
        tb-act-kind i cells + @ { ak }
        ak TB-ACT-CARD = if
          s"                         activeCardIndex = " emit-str tb-extra i cells + @ emit-num emit-nl
        else ak TB-ACT-PRINT = if
          s"                         printSwiftUIView(detailPaneView)" emit-line
        else ak TB-ACT-NEW-WIN = if
          s"                         openWindow(id: " emit-str
          tb-sub-a i cells + @ tb-sub-u i cells + @ emit-escaped-str-literal s" )" emit-line
        else ak TB-ACT-FONT = if
          s"                         NSFontManager.shared.orderFrontFontPanel(nil)" emit-line
        else ak TB-ACT-SAVEAS = if
          s"                         saveAsCurrentPane(detailPaneView)" emit-line
        else
          s"                         backend." emit-str tb-sub-a i cells + @ tb-sub-u i cells + @ emit-str s" ()" emit-line
        then then then then then
        s"                     }" emit-line
      then
    loop
    s"                 }" emit-line
    s"             }" emit-line
    card-count 0> if
      s"             if let cardIdx = activeCardIndex {" emit-line
      s"                 YSharpCardOverlay(cardIndex: cardIdx, activeCardIndex: $activeCardIndex)" emit-line
      s"             }" emit-line
    then
    s"         }" emit-line
    style-accent-u 0> if
      s"         .tint(Color(hex: " emit-str style-accent emit-escaped-str-literal s" ))" emit-line
      s"         .accentColor(Color(hex: " emit-str style-accent emit-escaped-str-literal s" ))" emit-line
    then
    s"     }" emit-line
    s" }" emit-line emit-nl
  loop

  s" struct YSharpSettingsView: View {" emit-line
  s\"     @AppStorage(\"ysharpFontSize\") private var fontSize: Double = " emit-str style-font-size emit-num emit-nl
  s"     var body: some View {" emit-line
  s"         Form {" emit-line
  s\"             Text(\"Y# Application Settings\").font(.headline)" emit-line
  s\"             Slider(value: $fontSize, in: 10...28, step: 1) { Text(\"Base Font Size: \\(Int(fontSize)) pt\") }" emit-line
  s"         }" emit-line
  s"         .padding(20)" emit-line
  s"         .frame(width: 360, height: 140)" emit-line
  s"     }" emit-line
  s" }" emit-line emit-nl

  s" @main struct YSharpApp: App {" emit-line
  style-closing-immediate? if
    s"     @NSApplicationDelegateAdaptor(YSharpAppDelegate.self) var appDelegate" emit-line
  then
  s"     @StateObject private var navState = YSharpNavState(initialTab: " emit-str
  false { found0? }
  sc-count 0 ?do
    sc-win i cells + @ 0= found0? 0= and if
      sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
      true to found0?
    then
  loop
  found0? 0= if s" nil" emit-str then
  s" )" emit-line
  s"     init() {" emit-line
  s"         NSApplication.shared.setActivationPolicy(.regular)" emit-line
  s"         NSApplication.shared.activate(ignoringOtherApps: true)" emit-line
  s"     }" emit-line
  s"     var body: some Scene {" emit-line
  s"         WindowGroup(" emit-str style-app-title emit-escaped-str-literal s" ) {" emit-line
  s"             ContentView_0(navState: navState)" emit-line
  s"         }" emit-line
  s"         .defaultSize(width: " emit-str style-win-w emit-num s" , height: " emit-str style-win-h emit-num s" )" emit-line
  mb-count 0> if
    s"         .commands {" emit-line
    mb-count 0 ?do
      mb-title-a i cells + @ mb-title-u i cells + @ { mta mtu }
      mta mtu s" Main" str-eq-ci? if
        s"             CommandGroup(replacing: .appSettings) {" emit-line
        mb-item-start i cells + @ { mis }
        mb-item-count i cells + @ { mic }
        mic 0 ?do
          mis i + { mi }
          mi-label-a mi cells + @ mi-label-u mi cells + @ { la lu }
          la lu s" SETTINGS" str-eq-ci? if
            s\"                 SettingsLink { Text(\"Settings...\") }.keyboardShortcut(\",\", modifiers: .command)" emit-line
          then
        loop
        s"             }" emit-line
      else
        s"             CommandMenu(" emit-str mta mtu emit-escaped-str-literal s" ) {" emit-line
        mb-item-start i cells + @ { mis }
        mb-item-count i cells + @ { mic }
        mic 0 ?do
          mis i + { mi }
          mi-kind mi cells + @ MI-DIVIDER = if
            s"                 Divider()" emit-line
          else
            mi-label-a mi cells + @ mi-label-u mi cells + @ { la lu }
            la lu s" UNDO" str-eq-ci? if
              s\"                 Button(\"Undo\") { NSApp.sendAction(Selector((\"undo:\")), to: nil, from: nil) }.keyboardShortcut(\"z\", modifiers: .command)" emit-line
            else la lu s" REDO" str-eq-ci? if
              s\"                 Button(\"Redo\") { NSApp.sendAction(Selector((\"redo:\")), to: nil, from: nil) }.keyboardShortcut(\"z\", modifiers: [.command, .shift])" emit-line
            else la lu s" CUT" str-eq-ci? if
              s\"                 Button(\"Cut\") { NSApp.sendAction(#selector(NSText.cut(_:)), to: nil, from: nil) }.keyboardShortcut(\"x\", modifiers: .command)" emit-line
            else la lu s" COPY" str-eq-ci? if
              s\"                 Button(\"Copy\") { NSApp.sendAction(#selector(NSText.copy(_:)), to: nil, from: nil) }.keyboardShortcut(\"c\", modifiers: .command)" emit-line
            else la lu s" PASTE" str-eq-ci? if
              s\"                 Button(\"Paste\") { NSApp.sendAction(#selector(NSText.paste(_:)), to: nil, from: nil) }.keyboardShortcut(\"v\", modifiers: .command)" emit-line
            else la lu s" BACK" str-eq-ci? if
              s\"                 Button(\"Back\") { navState.goBack() }.keyboardShortcut(\"[\", modifiers: .command).disabled(!navState.canGoBack)" emit-line
            else la lu s" FORWARD" str-eq-ci? if
              s\"                 Button(\"Forward\") { navState.goForward() }.keyboardShortcut(\"]\", modifiers: .command).disabled(!navState.canGoForward)" emit-line
            else la lu s" ALWAYS.ON.TOP" str-eq-ci? if
              s\"                 Toggle(\"Always on Top\", isOn: Binding(get: { navState.alwaysOnTop }, set: { _ in navState.toggleAlwaysOnTop() }))" emit-line
            else
              s"                 Button(" emit-str la lu emit-escaped-str-literal s" ) {}" emit-line
            then then then then then then then then
          then
        loop
        s"             }" emit-line
      then
    loop
    s"         }" emit-line
  then
  win-count 1 > if
    win-count 1 ?do
      i { w }
      s"         WindowGroup(id: " emit-str
      win-name-a w cells + @ win-name-u w cells + @ emit-escaped-str-literal
      s" ) {" emit-line
      s"             ContentView_" emit-str w emit-num s" (navState: YSharpNavState(initialTab: " emit-str
      false { fw? }
      sc-count 0 ?do
        sc-win i cells + @ w = fw? 0= and if
          sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
          true to fw?
        then
      loop
      fw? 0= if s" nil" emit-str then
      s" ))" emit-line
      s"         }" emit-line
      s"         .defaultSize(width: " emit-str style-win-w emit-num s" , height: " emit-str style-win-h emit-num s" )" emit-line
    loop
  then
  s"         Settings { YSharpSettingsView() }" emit-line
  s"     }" emit-line
  s" }" emit-line ;

\ ============================================================================
\ 2. Linux & BSD Target: GTK4 / Libadwaita (Vala)
\ ============================================================================

: emit-vala-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> GTK4 / Libadwaita Vala (Linux/BSD)" emit-line
  s" using Gtk;" emit-line
  s" using Adw;" emit-line emit-nl

  s" public class YSharpBackend : Object {" emit-line
  av-count 0 ?do
    1 emit-indent s" public " emit-str
    av-type i cells + @ TARGET-LINUX emit-target-type s"  " emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str s"  = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-LINUX emit-target-default
    then
    s" ;" emit-line
  loop
  bp-count 0 ?do
    1 emit-indent s" public " emit-str
    bp-ret-ty i cells + @ dup TY-VOID = if drop s" void" emit-str else TARGET-LINUX emit-target-type then
    s"  " emit-str bp-name-a i cells + @ bp-name-u i cells + @ emit-str s" () {}" emit-line
  loop
  s" }" emit-line emit-nl

  s" public class YSharpApp : Adw.Application {" emit-line
  s"     private YSharpBackend backend = new YSharpBackend();" emit-line
  s\"     public YSharpApp() { Object(application_id: \"org.ysharp.app\"); }" emit-line emit-nl
  s"     private string[] list_dir(string path) {" emit-line
  s"         var items = new GenericArray<string>();" emit-line
  s"         try {" emit-line
  s"             var dir = Dir.open(path, 0);" emit-line
  s"             string? name;" emit-line
  s"             while ((name = dir.read_name()) != null) {" emit-line
  s\"                 if (!name.has_prefix(\".\")) items.add(name);" emit-line
  s"             }" emit-line
  s"         } catch (Error e) {}" emit-line
  s"         return items.data;" emit-line
  s"     }" emit-line emit-nl
  s"     private void open_item(string path) {" emit-line
  s\"         try { AppInfo.launch_default_for_uri(\"file://\" + path, null); } catch (Error e) {}" emit-line
  s"     }" emit-line emit-nl

  s"     protected override void activate() {" emit-line
  s"         var win = new Adw.ApplicationWindow(this);" emit-line
  s"         win.title = " emit-str style-app-title emit-escaped-str-literal s" ;" emit-line
  s"         win.set_default_size(" emit-str style-win-w emit-num s" , " emit-str style-win-h emit-num s" );" emit-line
  s"         var toolbar_view = new Adw.ToolbarView();" emit-line
  s"         var header = new Adw.HeaderBar();" emit-line
  tb-count 0 ?do
    s"         var tb_" emit-str i emit-num s"  = new Gtk.Button.with_label(" emit-str
    tb-label-a i cells + @ tb-label-u i cells + @ emit-escaped-str-literal s" );" emit-line
    tb-act-kind i cells + @ TB-ACT-PRINT = if
      s"         tb_" emit-str i emit-num s" .clicked.connect(() => { new Gtk.PrintOperation().run(Gtk.PrintOperationAction.PRINT_DIALOG, win); });" emit-line
    else tb-act-kind i cells + @ TB-ACT-CARD = if
      tb-extra i cells + @ { cidx }
      s"         tb_" emit-str i emit-num s" .clicked.connect(() => {" emit-line
      s"             var dlg = new Adw.AlertDialog(" emit-str
      card-head-a cidx cells + @ card-head-u cidx cells + @ emit-escaped-str-literal s" , " emit-str
      card-body-a cidx cells + @ card-body-u cidx cells + @ emit-escaped-str-literal s" );" emit-line
      s\"             dlg.add_response(\"close\", \"Close\");" emit-line
      s"             dlg.present(win);" emit-line
      s"         });" emit-line
    else
      s"         tb_" emit-str i emit-num s" .clicked.connect(() => { backend." emit-str
      tb-sub-a i cells + @ tb-sub-u i cells + @ emit-str s" (); });" emit-line
    then then
    s"         header.pack_end(tb_" emit-str i emit-num s" );" emit-line
  loop
  s"         toolbar_view.add_top_bar(header);" emit-line
  s"         var paned = new Gtk.Paned(Gtk.Orientation.HORIZONTAL);" emit-line
  s"         paned.position = " emit-str style-sidebar-w emit-num s" ;" emit-line
  s"         var sidebar = new Gtk.ListBox();" emit-line
  s"         var stack = new Gtk.Stack();" emit-line
  sc-count 0 ?do
    s"         var lbl_" emit-str i emit-num s"  = new Gtk.Label(" emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal s" );" emit-line
    s"         sidebar.append(lbl_" emit-str i emit-num s" );" emit-line
    s"         var page_" emit-str i emit-num s"  = new Gtk.Box(Gtk.Orientation.VERTICAL, 10);" emit-line
    sc-elem-start i cells + @ { es }
    sc-elem-count i cells + @ { ec }
    ec 0 ?do
      es i + { eidx }
      ue-kind eidx cells + @ { k }
      ue-text-a eidx cells + @ { ta }
      ue-text-u eidx cells + @ { tu }
      ue-extra-a eidx cells + @ { ea }
      ue-extra-u eidx cells + @ { eu }
      ue-allow-open eidx cells + @ { ao? }
      k UI-TITLE = if
        s"         var t_" emit-str eidx emit-num s"  = new Gtk.Label(" emit-str ta tu emit-escaped-str-literal s" );" emit-line
        s\"         t_" emit-str eidx emit-num s\" .add_css_class(\"title-1\");" emit-line
        s"         page_" emit-str j emit-num s" .append(t_" emit-str eidx emit-num s" );" emit-line
      else k UI-DIVIDER = if
        s"         page_" emit-str j emit-num s" .append(new Gtk.Separator(Gtk.Orientation.HORIZONTAL));" emit-line
      else k UI-TEXT = if
        s"         page_" emit-str j emit-num s" .append(new Gtk.Label(" emit-str ta tu emit-escaped-str-literal s" ));" emit-line
      else k UI-BUTTON = if
        s"         var b_" emit-str eidx emit-num s"  = new Gtk.Button.with_label(" emit-str ta tu emit-escaped-str-literal s" );" emit-line
        s"         b_" emit-str eidx emit-num s" .clicked.connect(() => { backend." emit-str ea eu emit-str s" (); });" emit-line
        s"         page_" emit-str j emit-num s" .append(b_" emit-str eidx emit-num s" );" emit-line
      else k UI-SEGMENTED-LIST = if
        s"         var lb_" emit-str eidx emit-num s"  = new Gtk.ListBox();" emit-line
        s\"         lb_" emit-str eidx emit-num s\" .add_css_class(\"boxed-list\");" emit-line
        s"         foreach (var entry in list_dir(" emit-str ea eu emit-escaped-str-literal s" )) { lb_" emit-str eidx emit-num s" .append(new Gtk.Label(entry)); }" emit-line
        ao? if
          s"         lb_" emit-str eidx emit-num s" .row_activated.connect((r) => { open_item(" emit-str ea eu emit-escaped-str-literal s\"  + \"/\" + ((Gtk.Label)r.get_child()).label); });" emit-line
        then
        s"         page_" emit-str j emit-num s" .append(lb_" emit-str eidx emit-num s" );" emit-line
      else k UI-GRID = if
        s"         var fb_" emit-str eidx emit-num s"  = new Gtk.FlowBox();" emit-line
        s"         foreach (var entry in list_dir(" emit-str ea eu emit-escaped-str-literal s" )) { fb_" emit-str eidx emit-num s" .append(new Gtk.Label(entry)); }" emit-line
        ao? if
          s"         fb_" emit-str eidx emit-num s" .child_activated.connect((c) => { open_item(" emit-str ea eu emit-escaped-str-literal s\"  + \"/\" + ((Gtk.Label)c.get_child()).label); });" emit-line
        then
        s"         page_" emit-str j emit-num s" .append(fb_" emit-str eidx emit-num s" );" emit-line
      then then then then then then
    loop
    s"         stack.add_named(page_" emit-str i emit-num s" , " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal s" );" emit-line
  loop
  s"         sidebar.row_selected.connect((row) => { if (row != null) stack.set_visible_child_name(((Gtk.Label)row.get_child()).label); });" emit-line
  s"         paned.start_child = sidebar;" emit-line
  s"         paned.end_child = stack;" emit-line
  s"         toolbar_view.content = paned;" emit-line
  s"         win.content = toolbar_view;" emit-line
  s"         win.present();" emit-line
  s"     }" emit-line
  s"     public static int main(string[] args) { return new YSharpApp().run(args); }" emit-line
  s" }" emit-line ;

\ ============================================================================
\ 3. Windows Target: C# / WinUI 3
\ ============================================================================

: emit-winui-app ( -- )
  s" // Generated by Y# (ysharp) Forth Compiler -> C# / WinUI 3 (Windows)" emit-line
  s" using System;" emit-line
  s" using System.Diagnostics;" emit-line
  s" using System.IO;" emit-line
  s" using System.Linq;" emit-line
  s" using Microsoft.UI.Xaml;" emit-line
  s" using Microsoft.UI.Xaml.Controls;" emit-line emit-nl

  s" namespace YSharpApp {" emit-line
  s"     public class YSharpBackend {" emit-line
  av-count 0 ?do
    2 emit-indent s" public " emit-str
    av-type i cells + @ TARGET-WINDOWS emit-target-type s"  " emit-str
    av-name-a i cells + @ av-name-u i cells + @ emit-str s"  { get; set; } = " emit-str
    av-init-u i cells + @ 0> if
      av-init-a i cells + @ av-init-u i cells + @ emit-str
    else
      av-type i cells + @ TARGET-WINDOWS emit-target-default
    then
    s" ;" emit-line
  loop
  bp-count 0 ?do
    2 emit-indent s" public " emit-str
    bp-ret-ty i cells + @ dup TY-VOID = if drop s" void" emit-str else TARGET-WINDOWS emit-target-type then
    s"  " emit-str bp-name-a i cells + @ bp-name-u i cells + @ emit-str s" () {}" emit-line
  loop
  s"     }" emit-line emit-nl

  s"     public sealed class MainWindow : Window {" emit-line
  s"         private readonly YSharpBackend backend = new YSharpBackend();" emit-line
  s"         private readonly StackPanel detailPanel = new StackPanel { Spacing = 12, Margin = new Thickness(16) };" emit-line
  s"         public MainWindow() {" emit-line
  s"             Title = " emit-str style-app-title emit-escaped-str-literal s" ;" emit-line
  s"             var root = new Grid();" emit-line
  s"             root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });" emit-line
  s"             root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });" emit-line
  tb-count 0> if
    s"             var cmdBar = new CommandBar { DefaultLabelPosition = CommandBarDefaultLabelPosition.Right };" emit-line
    tb-count 0 ?do
      s"             var tbBtn_" emit-str i emit-num s"  = new AppBarButton { Label = " emit-str
      tb-label-a i cells + @ tb-label-u i cells + @ emit-escaped-str-literal s"  };" emit-line
      tb-act-kind i cells + @ TB-ACT-CARD = if
        tb-extra i cells + @ { cidx }
        s"             tbBtn_" emit-str i emit-num s" .Click += async (s, e) => { var d = new ContentDialog { Title = " emit-str
        card-head-a cidx cells + @ card-head-u cidx cells + @ emit-escaped-str-literal
        s" , Content = " emit-str
        card-body-a cidx cells + @ card-body-u cidx cells + @ emit-escaped-str-literal
        s\" , CloseButtonText = \"Close\", XamlRoot = Content.XamlRoot }; await d.ShowAsync(); };" emit-line
      else tb-act-kind i cells + @ TB-ACT-PRINT = if
        s"             tbBtn_" emit-str i emit-num s" .Click += async (s, e) => { await Windows.Graphics.Printing.PrintManager.ShowPrintUIAsync(); };" emit-line
      else
        s"             tbBtn_" emit-str i emit-num s" .Click += (s, e) => backend." emit-str
        tb-sub-a i cells + @ tb-sub-u i cells + @ emit-str s" ();" emit-line
      then then
      s"             cmdBar.PrimaryCommands.Add(tbBtn_" emit-str i emit-num s" );" emit-line
    loop
    s"             root.Children.Add(cmdBar);" emit-line
  then
  s"             var nav = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left, OpenPaneLength = " emit-str style-sidebar-w emit-num s"  };" emit-line
  sc-count 0 ?do
    s"             nav.MenuItems.Add(new NavigationViewItem { Content = " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s" , Tag = " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s"  });" emit-line
  loop
  s"             nav.Content = new ScrollViewer { Content = detailPanel };" emit-line
  s"             nav.SelectionChanged += (s, e) => RenderPage((e.SelectedItem as NavigationViewItem)?.Tag?.ToString());" emit-line
  s"             Grid.SetRow(nav, 1);" emit-line
  s"             root.Children.Add(nav);" emit-line
  s"             Content = root;" emit-line
  s"         }" emit-line emit-nl

  s"         private string[] ListDirectory(string path) => Directory.Exists(path) ? Directory.GetFileSystemEntries(path).Select(Path.GetFileName).OrderBy(x => x).ToArray() : Array.Empty<string>();" emit-line
  s"         private void OpenItem(string path) { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }" emit-line emit-nl

  s"         private void RenderPage(string tag) {" emit-line
  s"             detailPanel.Children.Clear();" emit-line
  s"             switch (tag) {" emit-line
  sc-count 0 ?do
    s"                 case " emit-str
    sc-label-a i cells + @ sc-label-u i cells + @ emit-escaped-str-literal
    s" :" emit-line
    sc-elem-start i cells + @ { es }
    sc-elem-count i cells + @ { ec }
    ec 0 ?do
      es i + { eidx }
      ue-kind eidx cells + @ { k }
      ue-text-a eidx cells + @ { ta }
      ue-text-u eidx cells + @ { tu }
      ue-extra-a eidx cells + @ { ea }
      ue-extra-u eidx cells + @ { eu }
      ue-allow-open eidx cells + @ { ao? }
      k UI-TITLE = if
        s"                     detailPanel.Children.Add(new TextBlock { Text = " emit-str ta tu emit-escaped-str-literal s" , FontSize = " emit-str style-title-size emit-num s"  });" emit-line
      else k UI-DIVIDER = if
        s"                     detailPanel.Children.Add(new MenuFlyoutSeparator());" emit-line
      else k UI-TEXT = if
        s"                     detailPanel.Children.Add(new TextBlock { Text = " emit-str ta tu emit-escaped-str-literal s" , FontSize = " emit-str style-font-size emit-num s"  });" emit-line
      else k UI-BUTTON = if
        s"                     var btn_" emit-str eidx emit-num s"  = new Button { Content = " emit-str ta tu emit-escaped-str-literal s" , MinWidth = " emit-str style-btn-w emit-num s" , MinHeight = " emit-str style-btn-h emit-num s"  };" emit-line
        s"                     btn_" emit-str eidx emit-num s" .Click += (s, e) => backend." emit-str ea eu emit-str s" ();" emit-line
        s"                     detailPanel.Children.Add(btn_" emit-str eidx emit-num s" );" emit-line
      else k UI-SEGMENTED-LIST = if
        s"                     var lv_" emit-str eidx emit-num s"  = new ListView { ItemsSource = ListDirectory(" emit-str ea eu emit-escaped-str-literal s" ), IsItemClickEnabled = " emit-str ao? if s" true" else s" false" then emit-str s"  };" emit-line
        ao? if
          s"                     lv_" emit-str eidx emit-num s" .ItemClick += (s, e) => OpenItem(Path.Combine(" emit-str ea eu emit-escaped-str-literal s" , e.ClickedItem.ToString()));" emit-line
        then
        s"                     detailPanel.Children.Add(lv_" emit-str eidx emit-num s" );" emit-line
      else k UI-GRID = if
        s"                     var gv_" emit-str eidx emit-num s"  = new GridView { ItemsSource = ListDirectory(" emit-str ea eu emit-escaped-str-literal s" ), IsItemClickEnabled = " emit-str ao? if s" true" else s" false" then emit-str s"  };" emit-line
        ao? if
          s"                     gv_" emit-str eidx emit-num s" .ItemClick += (s, e) => OpenItem(Path.Combine(" emit-str ea eu emit-escaped-str-literal s" , e.ClickedItem.ToString()));" emit-line
        then
        s"                     detailPanel.Children.Add(gv_" emit-str eidx emit-num s" );" emit-line
      then then then then then then
    loop
    s"                     break;" emit-line
  loop
  s"             }" emit-line
  s"         }" emit-line
  s"         Settings { YSharpSettingsView() }" emit-line
  s"     }" emit-line
  s" }" emit-line ;

: emit-target-app ( -- )
  app-target TARGET-MAC = if emit-swift-app exit then
  app-target TARGET-WINDOWS = if emit-winui-app exit then
  emit-vala-app ;
