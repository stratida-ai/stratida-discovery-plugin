import React, { useEffect, useState } from 'react';
import { DetailsList, IColumn, SelectionMode } from '@fluentui/react';

export interface ApplicationSummaryDto {
  applicationId: string;
  clientName: string;
  submittedDate: string;
  currentStage: string;
  assignedUnderwriter?: string;
  countryCode: string;
  creditScoreTier?: string;
  lastUpdatedUtc: string;
  isStalledFlag: boolean;
}

// Route: /onboarding/queue
// Constraint: Fixed horizontal layout (max 7 columns before horizontal scroll)
// Constraint: Server-side sorting supported only on indexed fields (ApplicationId, SubmittedDate, CurrentStage)
export const OnboardingQueueGrid: React.FC = () => {
  const [items, setItems] = useState<ApplicationSummaryDto[]>([]);

  useEffect(() => {
    fetch('/api/onboarding/applications')
      .then((res) => res.json())
      .then((data: ApplicationSummaryDto[]) => setItems(data));
  }, []);

  const columns: IColumn[] = [
    { key: 'col1', name: 'Application ID', fieldName: 'applicationId', minWidth: 100, maxWidth: 120, isSorted: true },
    { key: 'col2', name: 'Client Name', fieldName: 'clientName', minWidth: 160, maxWidth: 220 },
    { key: 'col3', name: 'Submitted Date', fieldName: 'submittedDate', minWidth: 110, maxWidth: 130 },
    { key: 'col4', name: 'Current Stage', fieldName: 'currentStage', minWidth: 120, maxWidth: 150 },
    { key: 'col5', name: 'Assigned Underwriter', fieldName: 'assignedUnderwriter', minWidth: 140, maxWidth: 180 },
  ];

  return (
    <div className="fixed-grid-container" style={{ maxWidth: '1024px', overflowX: 'hidden' }}>
      <DetailsList
        items={items}
        columns={columns}
        selectionMode={SelectionMode.none}
        setKey="onboarding-queue"
      />
    </div>
  );
};
