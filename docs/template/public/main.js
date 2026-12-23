// Platformus documentation: additions to the DocFX modern template.
export default {
  iconLinks: [
    {
      icon: 'github',
      href: 'https://github.com/Platformus/Platformus',
      title: 'GitHub'
    }
  ],

  // highlight.js has no Razor, so the Razor views ("cshtml" and "razor" blocks) are highlighted as HTML, otherwise
  // they would be shown as plain text without the background of the code.
  configureHljs: (hljs) => {
    hljs.registerAliases(['cshtml', 'razor'], { languageName: 'xml' })
  }
}
