import React from 'react';
import { Port } from 'Game/Game';
import PortPassPort from './PortPassPort';
import styles from './PortDetails.module.css';

interface PortDetailsProps {
  gameId: number;
  ports: Port[];
}

function PortDetails(props: PortDetailsProps) {
  const { gameId, ports } = props;

  return (
    <div className={styles.ports}>
      {ports.map((port) => {
        const { platformId, monitored, statistics } = port;

        return (
          <PortPassPort
            key={platformId}
            gameId={gameId}
            platformId={platformId}
            monitored={monitored}
            statistics={statistics}
          />
        );
      })}
    </div>
  );
}

export default PortDetails;
