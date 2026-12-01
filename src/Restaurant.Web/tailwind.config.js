/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./**/*.{razor,html,cshtml,cs}",
    "./wwwroot/**/*.js"
  ],
  safelist: [
    'table-status-available',
    'table-status-occupied',
    'table-status-serving',
    'table-status-billing',
    'table-status-paid',
    'table-status-inactive',
    { pattern: /(bg|border|text)-(emerald|amber|blue|rose|purple|slate)-(50|100|200|300|400|500|600|700|800|900)/ }
  ],
  darkMode: "class",
  theme: {
    extend: {},
  },
  plugins: [],
}
