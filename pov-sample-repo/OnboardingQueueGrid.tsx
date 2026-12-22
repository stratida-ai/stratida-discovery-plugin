import React from 'react';
import { DetailsList, IColumn, SelectionMode } from '@fluentui/react';
import { ApplicationSummaryDto } from '../models/ApplicationSummaryDto';

// Route: /onboarding/queue
// Constraint: Fixed horizontal layout (max 7 columns before horizontal scroll)
// Constraint: Server-side sorting supported only on indexed fields (ApplicationId, SubmittedDate, CurrentStage)
export const OnboardingQueueGrid: React.FC<{ items: ApplicationSummaryDto[] }> = ({ items }) => {
  const columns: IColumn[] = [
    { key: 'col1', name: 'Application ID', fieldName: 'ApplicationId', minWidth: 100, maxWidth: 120, isSorted: true },
    { key: 'col2', name: 'Client Name', fieldName: 'ClientName', minWidth: 160, maxWidth: 220 },
    { key: 'col3', name: 'Submitted Date', fieldName: 'SubmittedDate', minWidth: 110, maxWidth: 130 },
    { key: 'col4', name: 'Current Stage', fieldName: 'CurrentStage', minWidth: 120, maxWidth: 150 },
    { key: 'col5', name: 'Assigned Underwriter', fieldName: 'AssignedUnderwriter', minWidth: 140, maxWidth: 180 },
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