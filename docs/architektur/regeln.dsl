// Gemeinsame Prüfregeln für die Hinweise in Structurizr.
// Innerhalb eines Containers und bei Personen sagt eine Technologie am Pfeil nichts Neues.
// Zwischen Containern und Systemen bleibt sie Pflicht.
properties {
    "structurizr.inspection.model.relationship[component->component].technology" "ignore"
    "structurizr.inspection.model.relationship[person->softwaresystem].technology" "ignore"
    "structurizr.inspection.model.relationship[person->container].technology" "ignore"
    "structurizr.inspection.model.relationship[person->component].technology" "ignore"
}
