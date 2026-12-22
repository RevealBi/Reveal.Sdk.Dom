# Reveal JS round trips

Dashboards with sample data, used to test `RdashDocumentComparer`. Each one has three files:

- `<name>.dom.json`: the dashboard as this library writes it.
- `<name>.revealjs.json`: the same dashboard, loaded and saved without changes by Reveal JS 2.3.2
  (`RVDashboard.loadFromJson(json).toJsonString()`).
- `<name>.revealjs2.json`: the previous file, loaded and saved again the same way.
